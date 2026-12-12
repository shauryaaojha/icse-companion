using System.IO;
using System.Text.Json;

namespace Companion.Desktop.Features.Onboarding;

internal enum SetupStep
{
    Registration,
    Notebooks,
    Connection
}

internal sealed record OnboardingDraft(
    int SchemaVersion, Guid Revision, SetupStep Step, string Subjects,
    string Language, string Electives, bool NotebooksReady, bool IsComplete, long Sequence = 0)
{
    public static OnboardingDraft Empty { get; } =
        new(1, Guid.Empty, SetupStep.Registration, "", "", "", false, false);
}

internal sealed class OnboardingDraftStore(string directory)
{
    private readonly string path = Path.Combine(directory, "onboarding.json");

    public OnboardingDraft Load()
    {
        OnboardingDraft draft;
        try
        {
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            draft = JsonSerializer.Deserialize<OnboardingDraft>(stream)
                ?? throw new InvalidDataException("Missing onboarding data.");
        }
        catch (FileNotFoundException)
        {
            return OnboardingDraft.Empty;
        }
        catch (DirectoryNotFoundException)
        {
            return OnboardingDraft.Empty;
        }

        if (draft.SchemaVersion != 1 || draft.Revision == Guid.Empty || draft.Sequence < 0 ||
            !Enum.IsDefined(draft.Step) || draft.Subjects is null ||
            draft.Language is null || draft.Electives is null)
        {
            throw new InvalidDataException("Unsupported onboarding data.");
        }

        return draft;
    }

    public OnboardingDraft Save(OnboardingDraft draft)
    {
        Directory.CreateDirectory(directory);
        using var writeLock = new FileStream(
            Path.Combine(directory, "onboarding.lock"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        if (Load().Revision != draft.Revision)
            throw new InvalidOperationException("Setup changed in another window. Reopen the app before editing.");

        OnboardingDraft saved = draft with { Revision = Guid.NewGuid(), Sequence = checked(draft.Sequence + 1) };
        string temporaryPath = Path.Combine(directory, $"onboarding-{saved.Revision:N}.tmp");
        try
        {
            using (var file = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(file, saved);
                file.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, path, overwrite: true);
            return saved;
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }
}
