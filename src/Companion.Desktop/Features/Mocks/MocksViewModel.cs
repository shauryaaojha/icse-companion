using System.Globalization;
using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Companion.Contracts.Diagnostics;
using Companion.Contracts.Local;
using Companion.Contracts.Study;

namespace Companion.Desktop.Features.Mocks;

internal sealed partial class MocksViewModel : ObservableObject
{
    private readonly LocalBrokerClient client = new();
    private bool refreshing;
    private bool mutating;
    public event EventHandler? ActiveChanged;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Active), nameof(ShowActive), nameof(ShowAvailable), nameof(NeedsGuardian), nameof(HasGuardian), nameof(Results))]
    private MockOverview? overview;

    [ObservableProperty] private MockPaper? selectedPaper;
    [ObservableProperty] private MockRun? selectedRun;
    [ObservableProperty] private StudySubject? reserveSubject;
    [ObservableProperty] private string paperLabel = "";
    [ObservableProperty] private string reading = "15";
    [ObservableProperty] private string writing = "";
    [ObservableProperty] private string earned = "";
    [ObservableProperty] private string possible = "";
    [ObservableProperty] private string rubric = "";
    [ObservableProperty] private string coverage = "";
    [ObservableProperty] private string status = "";
    [ObservableProperty] private string clock = "";
    [ObservableProperty] private bool canSubmit;

    public MockRun? Active => Overview?.Active;
    public bool ShowActive => Active is not null;
    public bool ShowAvailable => Overview is not null && Active is null;
    public bool HasGuardian => Overview?.GuardianConfigured == true;
    public bool NeedsGuardian => Overview is { GuardianConfigured: false };
    public MockResultDisplay[] Results => Overview?.History.Select(run => new MockResultDisplay(run.Paper, run.Subject,
        run.Score is { } score ? $"{score.Earned:0.##}/{score.Possible:0.##} · {score.Earned / score.Possible:P0} of paper"
            : "Submitted · awaiting guardian review",
        run.Score?.Coverage ?? "", run.Score?.RubricSource ?? "")).ToArray() ?? [];

    public async Task RefreshAsync(bool reportErrors = false)
    {
        if (refreshing || mutating)
            return;

        refreshing = true;
        try
        {
            var reply = await client.SendStudyAsync(MockOperations.Overview, new { }, CancellationToken.None);
            if (reply.Data is { } data && data.Deserialize<MockOverview>(FixtureProtocol.Json) is { } current)
            {
                bool wasActive = ShowActive;
                string? paper = SelectedPaper?.Id;
                string? run = SelectedRun?.Id;
                Overview = current;
                SelectedPaper = current.Available.FirstOrDefault(item => item.Id == paper);
                SelectedRun = current.History.FirstOrDefault(item => item.Id == run);
                UpdateClock();
                if (wasActive != ShowActive)
                    ActiveChanged?.Invoke(this, EventArgs.Empty);
            }
            else if (reportErrors)
            {
                Status = reply.Error?.Message ?? "Mock profile is unavailable.";
            }
        }
        catch (Exception exception) when (IsLocalFailure(exception))
        {
            if (reportErrors)
                Status = "Mock profile is unavailable.";
        }
        finally
        {
            refreshing = false;
        }
    }

    public void UpdateClock()
    {
        if (Active is not { } run)
        {
            Clock = "";
            CanSubmit = false;
            return;
        }
        DateTimeOffset now = DateTimeOffset.UtcNow;
        DateTimeOffset read = Parse(run.ReadingDeadline);
        DateTimeOffset write = Parse(run.WritingDeadline);
        CanSubmit = now >= read && now < write;
        bool reading = now < read;
        TimeSpan remaining = (reading ? read : write) - now;
        Clock = remaining.TotalSeconds <= 0 ? "Time is up · submitting…" :
            $"{(reading ? "Reading" : "Writing")} · {(int)remaining.TotalHours:00}:{remaining.Minutes:00}:{remaining.Seconds:00} remaining";
    }

    [RelayCommand]
    private Task RefreshMockAsync() => RefreshAsync(reportErrors: true);

    [RelayCommand]
    private Task StartAsync() => SelectedPaper is { } selected
        ? MutateAsync(MockOperations.Start, new MockStart(Guid.NewGuid(), selected.Id))
        : ShowError("Select a reserved printed paper.");

    [RelayCommand]
    private Task SubmitAsync() => Active is { } run && CanSubmit
        ? MutateAsync(MockOperations.Submit, new MockSubmit(Guid.NewGuid(), run.Id))
        : ShowError("Submission opens after reading time.");

    public Task BackupAsync(string passphrase) =>
        MutateAsync(MockOperations.Backup, new GuardianBackup(Guid.NewGuid(), passphrase));

    public Task ConfigureAsync(string passphrase) => MutateAsync(MockOperations.ConfigureGuardian, new GuardianSetup(passphrase));

    public Task ReserveAsync(string passphrase) =>
        ReserveSubject is { } subject && int.TryParse(Reading, NumberStyles.None, CultureInfo.InvariantCulture, out int read) &&
        int.TryParse(Writing, NumberStyles.None, CultureInfo.InvariantCulture, out int write)
            ? MutateAsync(MockOperations.Reserve, new MockReservation(Guid.NewGuid(), passphrase, subject.Id, PaperLabel, read, write))
            : ShowError("Select a subject and enter reading and writing durations in whole minutes.");

    public Task ScoreAsync(string passphrase) =>
        SelectedRun is { } run && decimal.TryParse(Earned, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal earnedMarks) &&
        decimal.TryParse(Possible, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal possibleMarks)
            ? MutateAsync(MockOperations.Score, new MockMark(Guid.NewGuid(), passphrase, run.Id, earnedMarks, possibleMarks, Rubric, Coverage))
            : ShowError("Select a submitted paper and enter both raw marks.");

    private async Task MutateAsync(string operation, object input)
    {
        if (mutating)
            return;
        mutating = true;
        try
        {
            StudyReply response = await client.SendStudyAsync(operation, input, CancellationToken.None);
            Status = response.Error?.Message ?? "";
            if (operation == MockOperations.Backup && response.Data is { } payload &&
                payload.Deserialize<SavedBackup>(FixtureProtocol.Json) is { } saved)
                Status = $"Verified backup saved at {saved.Path}";
        }
        catch (Exception exception) when (IsLocalFailure(exception))
        {
            Status = "The broker could not confirm this change. Refresh before trying again.";
        }
        finally
        {
            mutating = false;
        }
        await RefreshAsync();
    }

    private Task ShowError(string message)
    {
        Status = message;
        return Task.CompletedTask;
    }

    private static DateTimeOffset Parse(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    private static bool IsLocalFailure(Exception ex) =>
        ex is IOException or InvalidDataException or JsonException or OperationCanceledException or UnauthorizedAccessException;
}

internal sealed record MockResultDisplay(string Paper, string Subject, string Mark, string Coverage, string Rubric);
