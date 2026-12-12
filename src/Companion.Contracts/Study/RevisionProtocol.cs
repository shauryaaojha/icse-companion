namespace Companion.Contracts.Study;

public static class RevisionOperations
{
    public const string ChapterRevision = "get_chapter_revision";
    public const string SaveConcept = "upsert_chapter_concept";
    public const string RecordAttempt = "record_attempt";
    public const string ScheduleRetest = "schedule_retest";
}

public sealed record StudyChapter(string Id, string SubjectId, string Title);
public sealed record ChapterRevisionInput(string ChapterId, string? Cursor);
public sealed record ConceptInput(Guid RequestId, string SubjectId, string NoteText, string SourceQuestionId,
    string? ChapterId, string? ConceptId, string? Title, string? Variation, string? NotebookPage);
public sealed record ConceptSaved(string? ConceptId, string? PendingMappingId, bool SourceAdded, int QuestionCount,
    int PaperCount, string NoteSaveStatus, string NoteText, bool HandwrittenConfirmed);
public sealed record ConceptRevision(string Id, string Title, string NoteText, int QuestionCount, int PaperCount,
    string[] Variations, string? NotebookPage, bool HandwrittenConfirmed, StudyAttempt? LastIndependentResult,
    string? NextRetestAt, string[] Aliases, ConceptQuestion[] Sources);
public sealed record ChapterRevision(string ChapterId, string Title, ConceptRevision[] Concepts, string[] UncoveredTopics,
    string? NextCursor, ChapterTopic[] Topics);
public sealed record ConceptQuestion(string Id, string Label);
public sealed record ChapterTopic(string Id, string Title);

public sealed record MistakeInput(string Category, string Correction, string? ConceptId = null, string? MissedPoint = null);
public sealed record AttemptInput(Guid RequestId, string SessionId, int ExpectedSessionVersion, string Assistance,
    int HintCount, string Outcome, string? QuestionId, string? RetestId, int? ElapsedMs, decimal? Earned,
    decimal? Possible, string? RubricSource, string? Feedback, bool ModelAnswerSeen, MistakeInput[]? Mistakes);
public sealed record StudyAttempt(string Id, string Assistance, string Outcome, int HintCount, decimal? Earned,
    decimal? Possible, string? RubricSource, string? Feedback, string SubmittedAt, int? ElapsedMs);
public sealed record AttemptSaved(StudyAttempt Attempt, int SessionVersion, string[] MistakeIds);
public sealed record RetestInput(Guid RequestId, string MistakeId, string FreshReference, string? ConceptId, int? SuggestedDelayDays);
public sealed record StudyRetest(string RetestId, string DueAt, string State, string FreshReference);
