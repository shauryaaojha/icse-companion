using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Net.Http;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Abhyas.Desktop.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Abhyas.Desktop.ViewModels;

public enum Screen { Pair, Loading, Today, Pledge, Focus, Break, Proof }

public sealed record LedgerRow(string Label, string Subject, string Minutes, string Status, bool Done, bool Open);
public sealed record ExamRow(string Name, string Date, string DaysLeft);
public sealed record Dot(bool Used, bool Ready);

public sealed partial class MainViewModel : ObservableObject
{
    private static readonly TimeZoneInfo Ist = TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
    private const int PollSeconds = 4;

    private readonly LocalStore _store = new();
    private readonly ApiClient _api;
    private readonly Wisdom _wisdom = WisdomStore.Load();
    private readonly DispatcherTimer _tick = new() { Interval = TimeSpan.FromSeconds(1) };
    private DeskState? _state;
    private DateTime _fetchedAt;
    private int _sinceFetch = PollSeconds;
    private bool _polling;
    private string _phase = "";
    private string? _qrFor;

    public event Action<bool>? StudyModeChanged;

    public MainViewModel()
    {
        _api = new ApiClient(_store);
        PairServer = _store.Settings.Server;
        Screen = _store.Token is null ? Screen.Pair : Screen.Loading;
        _tick.Tick += async (_, _) => await OnTick();
        _tick.Start();
    }

    // ------------------------------------------------------------- shared state

    [ObservableProperty] private Screen _screen;
    [ObservableProperty] private string? _flash;
    [ObservableProperty] private bool _offline;
    [ObservableProperty] private string _sessionLabel = "";
    [ObservableProperty] private string _pendingLine = "";
    [ObservableProperty] private ObservableCollection<Dot> _breakDots = [];
    [ObservableProperty] private string _breakLine = "";
    [ObservableProperty] private bool _canTakeBreak;
    [ObservableProperty] private bool _canTakeMeal;
    [ObservableProperty] private string _shortBreakLabel = "";
    [ObservableProperty] private string _mealBreakLabel = "";
    [ObservableProperty] private string _quickBreakLabel = "";

    // ------------------------------------------------------------- pairing

    [ObservableProperty] private string _pairServer = "";
    [ObservableProperty] private string _pairCode = "";
    [ObservableProperty] private string _pairName = "Study laptop";
    [ObservableProperty] private string? _pairError;
    [ObservableProperty] private bool _pairBusy;

    [RelayCommand]
    private async Task Pair()
    {
        PairError = null;
        var code = new string(PairCode.Where(char.IsDigit).ToArray());
        if (code.Length != 6) { PairError = "Enter the 6-digit code from Admin → Settings."; return; }
        PairBusy = true;
        try
        {
            PairError = await _api.PairAsync(PairServer, code, PairName);
            if (PairError is null) { Screen = Screen.Loading; _sinceFetch = PollSeconds; }
        }
        catch (Exception) { PairError = "Could not reach the server. Check the internet and the server address."; }
        finally { PairBusy = false; }
    }

    // ------------------------------------------------------------- today

    [ObservableProperty] private string _greeting = "";
    [ObservableProperty] private string _dateLine = "";
    [ObservableProperty] private string _examLine = "";
    [ObservableProperty] private string _ledgerSummary = "";
    [ObservableProperty] private ObservableCollection<LedgerRow> _ledger = [];
    [ObservableProperty] private ObservableCollection<ExamRow> _exams = [];
    [ObservableProperty] private ObservableCollection<Suggestion> _suggestions = [];
    [ObservableProperty] private string _suggestionsTitle = "";
    [ObservableProperty] private List<Subject> _subjects = [];
    [ObservableProperty] private string? _selectedSubjectId;
    [ObservableProperty] private Verse? _dayVerse;

    [RelayCommand]
    private Task Start() => Act("start", new { subjectId = SelectedSubjectId });

    [RelayCommand]
    private void OpenGuide() => Process.Start(new ProcessStartInfo($"{_api.Server}/guide") { UseShellExecute = true });

    // ------------------------------------------------------------- pledge

    [ObservableProperty] private string _pledgeText = "";

    [RelayCommand]
    private Task Pledge() => Act("pledge");

    // ------------------------------------------------------------- focus

    [ObservableProperty] private string _focusTitle = "";
    [ObservableProperty] private string _timerText = "";
    [ObservableProperty] private double _progress;
    [ObservableProperty] private string _focusedText = "";
    [ObservableProperty] private string _plannedText = "";
    [ObservableProperty] private string _chapterLine = "";
    [ObservableProperty] private Verse? _gitaVerse;
    [ObservableProperty] private string _cheer = "";
    [ObservableProperty] private bool _breakMenuOpen;
    [ObservableProperty] private bool _confirmEndOpen;
    [ObservableProperty] private string _endEarlyText = "";

    [RelayCommand] private void ToggleBreakMenu() { BreakMenuOpen = !BreakMenuOpen; ConfirmEndOpen = false; }
    [RelayCommand] private void ToggleConfirmEnd() { ConfirmEndOpen = !ConfirmEndOpen; BreakMenuOpen = false; }

    [RelayCommand]
    private async Task Break(string kind)
    {
        BreakMenuOpen = false;
        await Act(kind, kind == "quick" ? new { reason = "water / washroom" } : null);
    }

    [RelayCommand]
    private async Task Finish()
    {
        ConfirmEndOpen = false;
        await Act("finish");
    }

    // ------------------------------------------------------------- break

    [ObservableProperty] private string _breakTitle = "";
    [ObservableProperty] private string _breakTimerText = "";
    [ObservableProperty] private bool _breakOver;
    [ObservableProperty] private string _breakHint = "";
    [ObservableProperty] private Verse? _breakVerse;

    [RelayCommand]
    private Task EndBreak() => Act("end_break");

    // ------------------------------------------------------------- proof

    [ObservableProperty] private string _proofLabel = "";
    [ObservableProperty] private BitmapImage? _qrImage;

    // ------------------------------------------------------------- loop

    private async Task OnTick()
    {
        if (Screen != Screen.Pair && ++_sinceFetch >= PollSeconds) await Poll();
        Render();
        await GuardFocus();
    }

    // ------------------------------------------------------------- focus guard

    private int _guardTick;
    private bool _guarding;
    private readonly HashSet<string> _unreported = [];
    private DateTime _reportedAt = DateTime.MinValue;

    /// <summary>During pledge and focus, close blocked apps every 2 s and tell the guardian (at most once a minute).</summary>
    private async Task GuardFocus()
    {
        if (Screen is not (Screen.Pledge or Screen.Focus) || _guarding || ++_guardTick % 2 != 0) return;
        var apps = _state?.Rules.BlockedApps ?? FocusGuard.DefaultApps;
        if (apps.Length == 0) return;
        _guarding = true;
        try
        {
            var closed = await Task.Run(() => FocusGuard.CloseBlocked(apps));
            if (closed.Count > 0)
            {
                ShowFlash($"Closed {string.Join(", ", closed)}. Only ChatGPT stays open while you study.");
                _unreported.UnionWith(closed);
            }
            if (_unreported.Count > 0 && DateTime.UtcNow - _reportedAt > TimeSpan.FromMinutes(1))
            {
                var list = _unreported.ToArray();
                _reportedAt = DateTime.UtcNow;
                try { await _api.ActAsync("apps_closed", new { apps = list }); _unreported.Clear(); }
                catch (Exception) { /* offline: report with the next batch */ }
            }
        }
        finally { _guarding = false; }
    }

    public string GuardLine => "While you study, Abhyās closes browsers, WhatsApp and other distractions. ChatGPT stays open.";

    private async Task Poll()
    {
        if (_polling) return;
        _polling = true;
        _sinceFetch = 0;
        try
        {
            _state = await _api.StateAsync();
            _fetchedAt = DateTime.UtcNow;
            Offline = false;
        }
        catch (UnpairedException)
        {
            _store.ClearToken();
            _state = null;
            Screen = Screen.Pair;
            PairError = "This laptop was removed by the guardian. Pair it again.";
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            Offline = true;
        }
        finally { _polling = false; }
    }

    private async Task Act(string action, object? extra = null)
    {
        try
        {
            var r = await _api.ActAsync(action, extra);
            if (!string.IsNullOrEmpty(r.Message)) ShowFlash(r.Message);
        }
        catch (UnpairedException) { Screen = Screen.Pair; }
        catch (Exception) { ShowFlash("Could not reach Abhyas. Check the internet and try again."); }
        await Poll();
        Render();
    }

    private async void ShowFlash(string text)
    {
        Flash = text;
        await Task.Delay(7000);
        if (Flash == text) Flash = null;
    }

    private void Render()
    {
        var s = _state;
        if (s is null || Screen == Screen.Pair) return;
        var drift = (DateTime.UtcNow - _fetchedAt).TotalMilliseconds;
        var now = DateTimeOffset.UtcNow;
        var session = s.Session;

        var next = s.ActiveBreak is not null ? Screen.Break
            : session?.State switch { "pledge" => Screen.Pledge, "focus" => Screen.Focus, "proof" => Screen.Proof, _ => Screen.Today };
        var phase = next.ToString();
        if (_phase != "" && phase != _phase && (next is Screen.Proof or Screen.Focus || _phase == nameof(Screen.Break))) Chime.Play();
        bool wasStudy = _phase is nameof(Screen.Pledge) or nameof(Screen.Focus) or nameof(Screen.Break) or nameof(Screen.Proof);
        bool isStudy = next is Screen.Pledge or Screen.Focus or Screen.Break or Screen.Proof;
        if (_phase == "" || wasStudy != isStudy)
        {
            StudyModeChanged?.Invoke(isStudy);
            Power.KeepAwake(next is Screen.Focus or Screen.Break);
        }
        _phase = phase;
        Screen = next;

        var t = s.Today;
        int dayNo = DayNumber(t.Day);

        // Breaks, shown on every screen.
        BreakDots = new(Enumerable.Range(0, t.BreaksPerDay).Select(i => new Dot(i < t.BreaksUsed, i >= t.BreaksUsed && i < t.BreaksEarned)));
        BreakLine = t.BreaksAvailable > 0 ? $"Breaks {t.BreaksUsed}/{t.BreaksPerDay} · {t.BreaksAvailable} ready to take"
            : t.NextEarnInMs is double ms ? $"Breaks {t.BreaksUsed}/{t.BreaksPerDay} · next in {Minutes(Math.Max(0, ms - (session?.FocusRunning == true ? drift : 0)))}"
            : $"Breaks {t.BreaksUsed}/{t.BreaksPerDay} · all used today";
        BreakLine += t.MealUsed ? " · meal taken" : " · meal not yet";
        CanTakeBreak = t.BreaksAvailable > 0;
        CanTakeMeal = t.BreaksAvailable > 0 && !t.MealUsed;
        ShortBreakLabel = $"Short · {s.Rules.ShortBreakMinutes} min";
        MealBreakLabel = $"Meal · {s.Rules.MealBreakMinutes} min";
        QuickBreakLabel = $"Quick · {s.Rules.QuickBreakMinutes} min ({Math.Max(0, t.QuickPerDay - t.QuickUsed)} left)";
        PendingLine = s.PendingBreak is null ? "" : "Break request sent to your guardian. Keep going until they answer.";

        if (session is not null)
        {
            SessionLabel = (session.AddOn ? "ADD-ON SESSION" : $"SESSION {session.Slot} OF {t.CoreSessions}") + (session.Subject is null ? "" : $" · {session.Subject.ToUpperInvariant()}");
        }

        switch (next)
        {
            case Screen.Today: RenderToday(s, dayNo); break;
            case Screen.Pledge:
                DayVerse = _wisdom.Upanishad[dayNo % _wisdom.Upanishad.Count];
                PledgeText = string.IsNullOrWhiteSpace(s.Pledge) ? _wisdom.Pledge : s.Pledge;
                SessionLabel += $" · {session!.PlannedMinutes} MIN";
                break;
            case Screen.Focus: RenderFocus(session!, dayNo, drift); break;
            case Screen.Break: RenderBreak(s.ActiveBreak!, now); break;
            case Screen.Proof:
                ProofLabel = $"SESSION {session!.Slot} COMPLETE · {Minutes(session.FocusElapsedMs).ToUpperInvariant()}";
                if (_qrFor != session.SnapUrl) { _qrFor = session.SnapUrl; QrImage = Qr.Image(session.SnapUrl); }
                break;
        }
    }

    private void RenderToday(DeskState s, int dayNo)
    {
        var t = s.Today;
        var istNow = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Ist);
        var hour = istNow.Hour;
        var part = hour < 5 ? "Late night" : hour < 12 ? "Good morning" : hour < 17 ? "Good afternoon" : "Good evening";
        Greeting = string.IsNullOrWhiteSpace(s.StudentName) ? $"{part}." : $"{part}, {s.StudentName}.";
        DateLine = istNow.ToString("dddd, d MMMM");
        ExamLine = s.NextExam is { ExamAt: { } at } ne ? $"{ne.DaysLeft} days to {ne.Name} ({Ist2(at):ddd, d MMM})." : "";
        LedgerSummary = $"{Minutes(t.FocusMs)} focused · {t.Sessions.Count(x => x.State == "done")} of {t.CoreSessions} sessions";
        var slots = Math.Max(t.CoreSessions, t.Sessions.Count);
        Ledger = new(Enumerable.Range(0, slots).Select(i =>
        {
            var row = i < t.Sessions.Count ? t.Sessions[i] : null;
            var label = i < t.CoreSessions ? $"Session {i + 1}" : $"Add-on {i - t.CoreSessions + 1}";
            var status = row is null ? "—" : row.State switch { "done" => "DONE", "proof" => "PHOTO DUE", _ => "OPEN" };
            return new LedgerRow(label, row?.Subject ?? (row is null ? "" : "General study"), row is null ? "" : $"{row.Minutes} min", status, row?.State == "done", row is not null && row.State != "done");
        }));
        Exams = new(s.Subjects.Where(x => x.DaysLeft >= 0 && x.ExamAt is not null).Select(x => new ExamRow(x.Name, Ist2(x.ExamAt!.Value).ToString("ddd, d MMM"), $"{x.DaysLeft}d")));
        Suggestions = new(s.Suggestions);
        SuggestionsTitle = s.NextExam is null ? "" : $"NEXT IN {s.NextExam.Name.ToUpperInvariant()}";
        if (!ReferenceEquals(Subjects, s.Subjects) && (Subjects.Count != s.Subjects.Count)) Subjects = s.Subjects;
        SelectedSubjectId ??= s.NextExam?.Id ?? s.Subjects.FirstOrDefault()?.Id;
        DayVerse = _wisdom.Upanishad[dayNo % _wisdom.Upanishad.Count];
    }

    private void RenderFocus(Session session, int dayNo, double drift)
    {
        var focus = session.FocusElapsedMs + (session.FocusRunning ? drift : 0);
        var planned = session.PlannedMinutes * 60_000.0;
        var left = Math.Max(0, planned - focus);
        int elapsedMin = (int)(focus / 60000);
        TimerText = Clock(left);
        Progress = Math.Min(1, focus / planned);
        FocusedText = $"{Minutes(focus)} focused";
        PlannedText = $"{session.PlannedMinutes} min session";
        FocusTitle = session.FocusNote ?? (session.Chapters.Count > 0 ? string.Join(", ", session.Chapters.Select(c => c.Title)) : "Open your notebooks and begin.");
        ChapterLine = string.Join("     ", session.Chapters.Select(c => $"{c.Title} · {c.Notebook}"));
        GitaVerse = _wisdom.Gita[(dayNo * 3 + session.Slot * 2 + elapsedMin / 20) % _wisdom.Gita.Count];
        Cheer = _wisdom.Cheers.LastOrDefault(c => elapsedMin >= c.AtMinute)?.Text ?? "";
        EndEarlyText = $"End {Minutes(left)} early?";
    }

    private void RenderBreak(ActiveBreak b, DateTimeOffset now)
    {
        var started = b.StartedAt ?? now;
        var left = b.PlannedMinutes * 60_000.0 - (now - started).TotalMilliseconds;
        BreakOver = left < 0;
        BreakTitle = b.Kind switch { "meal" => "MEAL BREAK", "quick" => "QUICK BREAK", _ => "BREAK" };
        BreakTimerText = Clock(left, withHours: false);
        BreakHint = BreakOver ? $"You are {Minutes(-left)} over. Your guardian can see this."
            : b.Kind == "meal" ? "Eat away from the screen. Come back when the clock ends."
            : "Stand up, drink water, look out of a window. No phone scrolling.";
        BreakVerse = b.Kind == "meal" ? _wisdom.Meal : _wisdom.Gita.FirstOrDefault(v => v.Id == "6.17") ?? _wisdom.Meal;
    }

    // ------------------------------------------------------------- formatting

    private static DateTimeOffset Ist2(DateTimeOffset d) => TimeZoneInfo.ConvertTime(d, Ist);

    private static int DayNumber(string day) =>
        DateOnly.TryParse(day, out var d) ? d.DayNumber - new DateOnly(1970, 1, 1).DayNumber : 0;

    public static string Clock(double ms, bool withHours = true)
    {
        var neg = ms < 0;
        var t = (long)Math.Floor(Math.Abs(ms) / 1000);
        long h = t / 3600, m = t % 3600 / 60, sec = t % 60;
        var body = withHours || h > 0 ? $"{h}:{m:00}:{sec:00}" : $"{m:00}:{sec:00}";
        return neg ? "−" + body : body;
    }

    public static string Minutes(double ms)
    {
        var m = (int)Math.Round(ms / 60000);
        if (m < 60) return $"{m} min";
        var r = m % 60;
        return r > 0 ? $"{m / 60} h {r} min" : $"{m / 60} h";
    }
}
