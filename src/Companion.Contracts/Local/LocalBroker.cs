using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Companion.Contracts.Study;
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
public sealed record LocalRequest(int Version, Guid CorrelationId, string Operation, RegistrationImport? Registration, JsonElement? Payload = null);
public sealed record StudySnapshot(long Revision, string[] Subjects, int PaperCount, int QuestionCount,
    int FinishedQuestions, string? ActivePaper, string? SessionState, string? Checkpoint, StudySession? Session = null);

public sealed record LocalResponse(Guid CorrelationId, StudySnapshot? Snapshot, string? Error, StudyReply? Study = null);

public sealed class LocalBrokerClient
{
    public const string SnapshotOperation = "get_dashboard_snapshot";
    public const string ShutdownOperation = "shutdown_local_broker";
    public const string InactivityOperation = "pause_for_inactivity";
    public const string ImportOperation = "import_registration";

    public Task<LocalResponse> SendShutdownAsync(CancellationToken cancellationToken) =>
        SendAsync(new LocalRequest(1, Guid.NewGuid(), ShutdownOperation, null), cancellationToken);

    public Task<LocalResponse> GetSnapshotAsync(RegistrationImport? registration, CancellationToken cancellationToken) =>
        SendAsync(new LocalRequest(1, Guid.NewGuid(), registration is null ? SnapshotOperation : ImportOperation,
            registration), cancellationToken);

    public async Task<StudyReply> SendStudyAsync(string operation, object input, CancellationToken cancellationToken)
    {
        var request = new LocalRequest(1, Guid.NewGuid(), operation, null,
            JsonSerializer.SerializeToElement(input, FixtureProtocol.Json));
        LocalResponse response = await SendAsync(request, cancellationToken);
        return response.Study ?? new(0, null, new("TEMPORARY_UNAVAILABLE",
            response.Error ?? "Study broker did not return a result."));
    }

    private static async Task<LocalResponse> SendAsync(LocalRequest request, CancellationToken cancellationToken)
    {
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
