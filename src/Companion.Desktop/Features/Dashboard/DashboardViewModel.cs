using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Companion.Contracts.Diagnostics;
using Companion.Contracts.Local;
using Companion.Contracts.Study;
using Companion.Desktop.Features.Onboarding;

namespace Companion.Desktop.Features.Dashboard;

internal sealed partial class DashboardViewModel(OnboardingDraftStore store) : ObservableObject
{
    private readonly LocalBrokerClient client = new();
    private readonly Stopwatch clock = new();
    private Guid? importedDraftId;
    private bool isRefreshing;
    private SetSessionStateInput? pendingState;
    private TimeSpan elapsedAtSync;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SessionTitle), nameof(SessionDetails), nameof(ProgressSummary), nameof(NextSuggestion), nameof(RegisteredSubjects))]
    [NotifyPropertyChangedFor(nameof(ShowPause), nameof(ShowBreak), nameof(ShowResume), nameof(ShowFinish), nameof(ShowClock))]
    [NotifyCanExecuteChangedFor(nameof(ChangeStateCommand))]
    private StudySnapshot? snapshot;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ChangeStateCommand))]
    private bool connected;

    [ObservableProperty]
    private string status = "Connecting to the local study profile…";

    [ObservableProperty]
    private string clockText = "Active time 00:00:00";

    [ObservableProperty]
    private string sessionMessage = "";

    public bool ShowPause => Snapshot?.SessionState is "active" or "on_break";
    public bool ShowBreak => Snapshot?.SessionState == "active";
    public bool ShowResume => Snapshot?.SessionState is "paused" or "on_break";
    public bool ShowFinish => Snapshot?.Session is not null;
    public bool ShowClock => Snapshot?.Session is not null;

    public string SessionTitle => Snapshot?.ActivePaper ?? (Snapshot is null ? "Study profile" : "No active study session");

    public string SessionDetails => Snapshot?.SessionState switch
    {
        "active" => Snapshot.Checkpoint is { } key ? $"Studying question {key}." : "Study session in progress.",
        "on_break" => Snapshot.Checkpoint is { } key ? $"On break · question {key} saved." : "On break.",
        "paused" => Snapshot.Checkpoint is { } key ? $"Paused at question {key}." : "Session paused.",
        _ => Snapshot is null ? "Study data will appear when the local broker responds." : "Your current paper will appear here after it is registered."
    };

    public string ProgressSummary => Snapshot is { } data
        ? $"{data.PaperCount} practice papers · {data.QuestionCount} indexed questions · {data.FinishedQuestions} completed"
        : "Progress is unavailable while connecting.";

    public string RegisteredSubjects => Snapshot?.Subjects is { Length: > 0 } subjects
        ? string.Join(", ", subjects)
        : "Add registered subjects in Setup.";

    public string NextSuggestion => Snapshot switch
    {
        null => "Connect to the local study profile to see the next step.",
        { Checkpoint: { } key } => $"Return to {Snapshot.ActivePaper}, question {key}.",
        { ActivePaper: { } paper } => $"Continue {paper}.",
        { Subjects.Length: 0 } => "Complete registration in Setup.",
        _ => "Start with a sample paper from one of your registered subjects after ChatGPT Desktop is connected."
    };

    public async Task RefreshAsync()
    {
        if (isRefreshing)
            return;

        isRefreshing = true;
        try
        {
            OnboardingDraft draft = store.Load();
            RegistrationImport? registration = draft.IsComplete && draft.Revision != importedDraftId
                ? new(draft.Revision, draft.Sequence, draft.Subjects, draft.Language, draft.Electives)
                : null;
            LocalResponse response = await client.GetSnapshotAsync(registration, CancellationToken.None);
            if (response.Snapshot is not { } current)
            {
                SetDisconnected(response.Error ?? "The study profile did not respond.");
                return;
            }

            // A refresh started before an acknowledged UI mutation can finish after it.
            if (Snapshot is null || !Connected || Snapshot.Revision <= current.Revision)
                ApplySnapshot(current);
            if (registration is not null)
                importedDraftId = registration.DraftId;

            Connected = true;
            Status = $"Local profile connected · revision {Snapshot?.Revision ?? current.Revision}";
        }
        catch (Exception exception) when (IsLocalFailure(exception))
        {
            SetDisconnected(Snapshot is null ? "Local profile unavailable. Start the Home broker."
                : "Local profile disconnected. Showing the last saved snapshot.");
        }
        finally
        {
            isRefreshing = false;
        }
    }

    public async Task PauseForInactivityAsync()
    {
        clock.Stop();
        UpdateClock();
        try
        {
            await client.SendStudyAsync(LocalBrokerClient.InactivityOperation, new { }, CancellationToken.None);
        }
        catch (Exception exception) when (IsLocalFailure(exception))
        {
            SetDisconnected("The local profile did not confirm the automatic pause.");
        }
        await RefreshAsync();
    }

    public void UpdateClock()
    {
        TimeSpan elapsed = elapsedAtSync + clock.Elapsed;
        string prefix = Snapshot?.SessionState == "on_break" ? "Break time" : "Active time";
        ClockText = $"{prefix} {(long)elapsed.TotalHours:00}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
    }

    private bool CanChangeState(string? target) =>
        Connected && target switch
        {
            "active" => ShowResume,
            "on_break" => ShowBreak,
            "paused" => ShowPause,
            "finished" => ShowFinish,
            _ => false
        };

    [RelayCommand(CanExecute = nameof(CanChangeState))]
    private async Task ChangeStateAsync(string target, CancellationToken cancellationToken)
    {
        if (!CanChangeState(target) || Snapshot?.Session is not { } session)
            return;

        SetSessionStateInput request = pendingState is { } previous && previous.SessionId == session.Id &&
            previous.ExpectedSessionVersion == session.SessionVersion && previous.TargetState == target
            ? previous
            : new(Guid.NewGuid(), session.Id, session.SessionVersion, target);
        pendingState = request;
        SessionMessage = "Saving session…";

        try
        {
            StudyReply reply = await client.SendStudyAsync(StudyOperations.SetSessionState, request, cancellationToken);
            if (reply.Error is { } error)
            {
                if (error.Code != "TEMPORARY_UNAVAILABLE")
                    pendingState = null;
                SessionMessage = error.Message;
                await RefreshAsync();
                return;
            }

            StudySession? updated = reply.Data?.Deserialize<StudySession>(FixtureProtocol.Json);
            if (updated is null)
            {
                SessionMessage = "The broker did not confirm the session change. Try again after reconnecting.";
                return;
            }

            pendingState = null;
            SessionMessage = "";
            if (Snapshot is { } current && current.Revision <= reply.Revision && current.Session?.Id == session.Id)
            {
                bool finished = updated.State == "finished";
                ApplySnapshot(current with
                {
                    Revision = reply.Revision,
                    Session = finished ? null : updated,
                    ActivePaper = finished ? null : updated.PaperLabel,
                    SessionState = finished ? null : updated.State,
                    Checkpoint = finished ? null : current.Checkpoint
                });
            }

            await RefreshAsync();
        }
        catch (Exception exception) when (IsLocalFailure(exception))
        {
            SessionMessage = "The session change could not be confirmed. Try again after reconnecting.";
            SetDisconnected("Local profile disconnected. Showing the last saved snapshot.");
        }
    }

    private void ApplySnapshot(StudySnapshot current)
    {
        StudySession? last = Snapshot?.Session;
        Snapshot = current;
        if (Connected && last == current.Session)
            return;

        clock.Reset();
        StudySession? session = current.Session;
        elapsedAtSync = session?.State == "on_break" ? TimeSpan.Zero : TimeSpan.FromMilliseconds(session?.ElapsedActiveMs ?? 0);
        if (session?.State is "active" or "on_break" &&
            DateTimeOffset.TryParse(session.IntervalStartAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var start))
        {
            TimeSpan open = DateTimeOffset.UtcNow - start;
            if (open > TimeSpan.Zero)
                elapsedAtSync += open;
            clock.Start();
        }
        UpdateClock();
    }

    private void SetDisconnected(string reason)
    {
        Connected = false;
        clock.Stop();
        Status = reason;
    }

    private static bool IsLocalFailure(Exception exception) =>
        exception is IOException or InvalidDataException or UnauthorizedAccessException or OperationCanceledException or JsonException;
}
