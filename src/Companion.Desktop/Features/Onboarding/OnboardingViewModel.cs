using System.IO;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Companion.Contracts.Local;

namespace Companion.Desktop.Features.Onboarding;

internal sealed partial class OnboardingViewModel : ObservableObject
{
    private readonly OnboardingDraftStore store;
    private OnboardingDraft draft;


    public OnboardingViewModel(OnboardingDraftStore store)
    {
        this.store = store;
        try
        {
            draft = store.Load();
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            draft = OnboardingDraft.Empty;
            message = "The saved setup could not be opened. Check the local profile before saving again.";
        }

        subjects = draft.Subjects;
        language = draft.Language;
        electives = draft.Electives;
        notebooksReady = draft.NotebooksReady;
        step = draft.Step;
    }

    public event EventHandler? Completed;

    public bool IsComplete => draft.IsComplete;
    public bool IsRegistrationStep => Step == SetupStep.Registration;
    public bool IsNotebookStep => Step == SetupStep.Notebooks;
    public bool IsConnectionStep => Step == SetupStep.Connection;
    public bool CanGoBack => !IsRegistrationStep;
    public string ContinueLabel => IsConnectionStep ? "Finish local setup" : "Continue";
    public int StepNumber => (int)Step + 1;
    public string StepLabel => Step switch
    {
        SetupStep.Registration => "1 of 3 · Registration",
        SetupStep.Notebooks => "2 of 3 · Notebooks",
        SetupStep.Connection => "3 of 3 · Connection",
        _ => throw new InvalidOperationException("Unknown setup step.")
    };

    [ObservableProperty]
    private string subjects;

    [ObservableProperty]
    private string language;

    [ObservableProperty]
    private string electives;

    [ObservableProperty]
    private bool notebooksReady;

    [ObservableProperty]
    private string message = "";

    [ObservableProperty]
    private string connectionStatus = "Local connection has not been checked.";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRegistrationStep), nameof(IsNotebookStep), nameof(IsConnectionStep))]
    [NotifyPropertyChangedFor(nameof(CanGoBack), nameof(ContinueLabel), nameof(StepLabel), nameof(StepNumber))]
    private SetupStep step;

    [RelayCommand]
    private void Advance()
    {
        if (IsRegistrationStep && !HasSubject())
        {
            Message = "Enter at least one registered subject.";
            return;
        }

        if (IsNotebookStep && !NotebooksReady)
        {
            Message = "Confirm that both notebooks are ready, or save this step for later.";
            return;
        }

        if (IsConnectionStep)
        {
            if (Persist(Step, isComplete: true))
                Completed?.Invoke(this, EventArgs.Empty);
            return;
        }

        Persist(Step + 1, isComplete: false);
    }

    [RelayCommand]
    private void Back()
    {
        if (CanGoBack)
            Persist(Step - 1, isComplete: false);
    }

    [RelayCommand]
    private void Save() => Persist(Step, IsComplete);

    [RelayCommand]
    private async Task CheckConnectionAsync(CancellationToken cancellationToken)
    {
        try
        {
            ConnectionStatus = "Checking local study profile…";
            var client = new LocalBrokerClient();
            LocalResponse response = await client.GetSnapshotAsync(null, cancellationToken);
            ConnectionStatus = response.Snapshot is { } snapshot
                ? $"Local study database is reachable at revision {snapshot.Revision}. ChatGPT Desktop verification is pending."
                : response.Error ?? "The local broker did not return a snapshot.";
        }
        catch (Exception exception) when (
            exception is IOException or InvalidDataException or UnauthorizedAccessException or OperationCanceledException or JsonException)
        {
            ConnectionStatus = "Local profile unavailable. Start the Home broker and try again.";
        }
    }

    private bool HasSubject() =>
        Subjects.Split([',', '\r', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Length > 0;

    private bool Persist(SetupStep nextStep, bool isComplete)
    {
        try
        {
            draft = store.Save(draft with
            {
                Step = nextStep,
                Subjects = Subjects.Trim(),
                Language = Language.Trim(),
                Electives = Electives.Trim(),
                NotebooksReady = NotebooksReady,
                IsComplete = isComplete
            });

            Step = draft.Step;
            Message = "Setup saved on this Windows profile.";
            return true;
        }
        catch (InvalidOperationException exception)
        {
            Message = exception.Message;
            return false;
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or JsonException)
        {
            Message = "Setup could not be saved. Check that this Windows profile can write to its local app data.";
            return false;
        }
    }
}
