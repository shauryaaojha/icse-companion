using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using Companion.Contracts.Local;
using Companion.Desktop.Features.Onboarding;

namespace Companion.Desktop.Features.Dashboard;

internal sealed partial class DashboardViewModel(OnboardingDraftStore store) : ObservableObject
{
    private readonly LocalBrokerClient client = new();
    private Guid? importedDraftId;
    private bool isRefreshing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SessionTitle), nameof(SessionDetails), nameof(ProgressSummary), nameof(NextSuggestion), nameof(RegisteredSubjects))]
    private StudySnapshot? snapshot;

    [ObservableProperty]
    private string status = "Connecting to the local study profile…";

    public string SessionTitle => Snapshot?.ActivePaper ?? (Snapshot is null ? "Study profile" : "No active study session");

    public string SessionDetails => Snapshot?.SessionState switch
    {
        "active" => Snapshot.Checkpoint is { } key ? $"Studying question {key}." : "Study session in progress.",
        "on_break" => "On break.",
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
                Status = response.Error ?? "The study profile did not respond.";
                return;
            }

            if (Snapshot is null || Snapshot.Revision != current.Revision)
                Snapshot = current;
            if (registration is not null)
                importedDraftId = registration.DraftId;

            Status = $"Local profile connected · revision {current.Revision}";
        }
        catch (Exception exception) when (
            exception is IOException or InvalidDataException or UnauthorizedAccessException or OperationCanceledException or JsonException)
        {
            Status = Snapshot is null ? "Local profile unavailable. Start the Home broker."
                : "Local profile disconnected. Showing the last saved snapshot.";
        }
        finally
        {
            isRefreshing = false;
        }
    }
}
