using System.ComponentModel;
using Companion.Contracts.Study;
using ModelContextProtocol.Server;

namespace Companion.Mcp.Study;

[McpServerToolType]
internal sealed class RevisionTools
{
    [McpServerTool(Name = RevisionOperations.ChapterRevision, ReadOnly = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Read chapter notes, distinct source counts, variations, independent results and syllabus gaps.")]
    public static Task<CommittedStudyResult<ChapterRevision>> ChapterAsync(
        string chapterId, CancellationToken cancellationToken, string? cursor = null) =>
        StudyTools.CallAsync<ChapterRevision>(RevisionOperations.ChapterRevision, new ChapterRevisionInput(chapterId, cursor), cancellationToken);

    [McpServerTool(Name = RevisionOperations.SaveConcept, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Save exact Notes copy text with a practice question. Use a confirmed chapter or existing concept ID. Without a chapter the note is pending.")]
    public static Task<CommittedStudyResult<ConceptSaved>> SaveConceptAsync(
        Guid requestId, string subjectId, string noteText, string sourceQuestionId, CancellationToken cancellationToken,
        string? chapterId = null, string? conceptId = null, string? title = null, string? variation = null, string? notebookPage = null) =>
        StudyTools.CallAsync<ConceptSaved>(RevisionOperations.SaveConcept,
            new ConceptInput(requestId, subjectId, noteText, sourceQuestionId, chapterId, conceptId, title, variation, notebookPage), cancellationToken);

    [McpServerTool(Name = RevisionOperations.RecordAttempt, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Record a guided or independent answer after submission. Provide marks and denominator only with an available rubric.")]
    public static Task<CommittedStudyResult<AttemptSaved>> RecordAttemptAsync(
        Guid requestId, string sessionId, int expectedSessionVersion, string assistance, int hintCount, string outcome,
        bool modelAnswerSeen, CancellationToken cancellationToken, string? questionId = null, string? retestId = null,
        int? elapsedMs = null, decimal? earned = null, decimal? possible = null, string? rubricSource = null,
        string? feedback = null, MistakeInput[]? mistakes = null) =>
        StudyTools.CallAsync<AttemptSaved>(RevisionOperations.RecordAttempt,
            new AttemptInput(requestId, sessionId, expectedSessionVersion, assistance, hintCount, outcome, questionId,
                retestId, elapsedMs, earned, possible, rubricSource, feedback, modelAnswerSeen, mistakes), cancellationToken);

    [McpServerTool(Name = RevisionOperations.ScheduleRetest, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Schedule an unseen retest for a recorded mistake, using a fresh question reference and optional delay.")]
    public static Task<CommittedStudyResult<StudyRetest>> ScheduleRetestAsync(
        Guid requestId, string mistakeId, string freshReference, CancellationToken cancellationToken,
        string? conceptId = null, int? suggestedDelayDays = null) =>
        StudyTools.CallAsync<StudyRetest>(RevisionOperations.ScheduleRetest,
            new RetestInput(requestId, mistakeId, freshReference, conceptId, suggestedDelayDays), cancellationToken);
}
