using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using Companion.Contracts.Diagnostics;

namespace Companion.Contracts.Local;

public static class LocalProfile
{
    public static string DirectoryPath => Path.TrimEndingDirectorySeparator(Path.GetFullPath(
        Environment.GetEnvironmentVariable("ICSE_COMPANION_DEV_PROFILE") ??
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ICSECompanion", "Development")));

    public static string PipeName
    {
        get
        {
            string scope = $"{Environment.UserDomainName}\\{Environment.UserName}|{DirectoryPath}".ToUpperInvariant();
            return "ICSE.Companion.Local.v1." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(scope)));
        }
    }
}

public sealed record RegistrationImport(Guid DraftId, long Sequence, string Subjects, string Language, string Electives);
public sealed record LocalRequest(int Version, Guid CorrelationId, string Operation, RegistrationImport? Registration);
public sealed record StudySnapshot(long Revision, string[] Subjects, int PaperCount, int QuestionCount,
    int FinishedQuestions, string? ActivePaper, string? SessionState, string? Checkpoint);

public sealed record LocalResponse(Guid CorrelationId, StudySnapshot? Snapshot, string? Error);

public sealed class LocalBrokerClient
{
    public const string SnapshotOperation = "get_dashboard_snapshot";
    public const string ImportOperation = "import_registration";

    public async Task<LocalResponse> GetSnapshotAsync(RegistrationImport? registration, CancellationToken cancellationToken)
    {
        var request = new LocalRequest(1, Guid.NewGuid(),
            registration is null ? SnapshotOperation : ImportOperation, registration);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(3));

        using var pipe = new NamedPipeClientStream(".", LocalProfile.PipeName, PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await pipe.ConnectAsync(deadline.Token);
        await JsonPipeFrames.WriteAsync(pipe, request, deadline.Token);
        LocalResponse response = await JsonPipeFrames.ReadAsync<LocalResponse>(pipe, deadline.Token);
        return response.CorrelationId == request.CorrelationId
            ? response
            : throw new InvalidDataException("Unexpected dashboard response.");
    }
}
