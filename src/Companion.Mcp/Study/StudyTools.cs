using System.ComponentModel;
using System.Text.Json;
using Companion.Contracts.Diagnostics;
using Companion.Contracts.Local;
using Companion.Contracts.Study;
using ModelContextProtocol;
using ModelContextProtocol.Server;

namespace Companion.Mcp.Study;

public sealed record CommittedStudyResult<T>(long Revision, T Data);

[McpServerToolType]
internal sealed class StudyTools
{
    [McpServerTool(Name = StudyOperations.Context, ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Get registered subjects, practice papers, the latest session, checkpoint and progress versions. Reserved mock content is excluded.")]
    public static Task<CommittedStudyResult<StudyContext>> ReadContextAsync(
        CancellationToken cancellationToken, string? subjectId = null, string? afterQuestionId = null, string? chapterId = null) =>
        CallAsync<StudyContext>(StudyOperations.Context, new StudyContextInput(subjectId, afterQuestionId, chapterId), cancellationToken);

    [McpServerTool(Name = StudyOperations.RegisterPaper, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Register confirmed practice paper metadata and question references. Reuse requestId and inputs after timeout. Use dotted subpart keys such as 2.a.")]
    public static Task<CommittedStudyResult<RegisteredPaper>> RegisterPaperAsync(
        Guid requestId, string subjectId, string indexingStatus, QuestionReference[] questionRefs,
        CancellationToken cancellationToken, string? publisher = null, string? edition = null, string? setLabel = null,
        string? chosenPaperId = null, PageIssue[]? pageIssues = null) =>
        CallAsync<RegisteredPaper>(StudyOperations.RegisterPaper,
            new RegisterPaperInput(requestId, subjectId, indexingStatus, questionRefs, publisher, edition, setLabel, chosenPaperId, pageIssues),
            cancellationToken);

    [McpServerTool(Name = StudyOperations.StartSession, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Start or resume a practice session. A different open paper is paused before switching.")]
    public static Task<CommittedStudyResult<StudySession>> StartOrResumeAsync(
        Guid requestId, string paperId, CancellationToken cancellationToken,
        string? sessionId = null, int? expectedSessionVersion = null) =>
        CallAsync<StudySession>(StudyOperations.StartSession,
            new StartSessionInput(requestId, paperId, sessionId, expectedSessionVersion), cancellationToken);

    [McpServerTool(Name = StudyOperations.UpdateProgress, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Commit question stage and optional concise feedback. Pass expectedProgressVersion when editing an existing entry.")]
    public static Task<CommittedStudyResult<SavedProgress>> UpdateProgressAsync(
        Guid requestId, string sessionId, int expectedSessionVersion, string questionId, string stage,
        CancellationToken cancellationToken, int? expectedProgressVersion = null, string? feedback = null, string? correction = null) =>
        CallAsync<SavedProgress>(StudyOperations.UpdateProgress,
            new UpdateProgressInput(requestId, sessionId, expectedSessionVersion, questionId, stage, expectedProgressVersion, feedback, correction),
            cancellationToken);

    [McpServerTool(Name = StudyOperations.SetSessionState, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Change a practice session to active, on_break, paused or finished with its current session version.")]
    public static Task<CommittedStudyResult<StudySession>> SetStateAsync(
        Guid requestId, string sessionId, int expectedSessionVersion, string targetState, CancellationToken cancellationToken) =>
        CallAsync<StudySession>(StudyOperations.SetSessionState,
            new SetSessionStateInput(requestId, sessionId, expectedSessionVersion, targetState), cancellationToken);

    internal static async Task<CommittedStudyResult<T>> CallAsync<T>(
        string operation, object input, CancellationToken cancellationToken)
    {
        try
        {
            var client = new LocalBrokerClient();
            StudyReply response = await client.SendStudyAsync(operation, input, cancellationToken);
            if (response.Error is { } error)
                throw new McpException($"{error.Code}: {error.Message}");

            T? data = response.Data is { } json ? json.Deserialize<T>(FixtureProtocol.Json) : default;
            return data is null
                ? throw new McpException("TEMPORARY_UNAVAILABLE: The study broker did not return data.")
                : new(response.Revision, data);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested &&
            exception is IOException or InvalidDataException or OperationCanceledException or UnauthorizedAccessException or JsonException)
        {
            throw new McpException("TEMPORARY_UNAVAILABLE: The local study broker is unavailable.");
        }
    }
}
