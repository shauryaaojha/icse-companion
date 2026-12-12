using System.Text.Json;

namespace Companion.Contracts.Study;

public static class StudyOperations
{
    public const string Context = "get_study_context";
    public const string RegisterPaper = "register_paper";
    public const string StartSession = "start_or_resume_session";
    public const string UpdateProgress = "update_question_progress";
    public const string SetSessionState = "set_session_state";
}

public sealed record StudyContextInput(string? SubjectId = null, string? AfterQuestionId = null, string? ChapterId = null);
public sealed record QuestionReference(string Key, string? ParentKey = null, string? SourceLocator = null,
    int? MarksPossible = null, bool Compulsory = false);
public sealed record PageIssue(int Page, string Reason);
public sealed record RegisterPaperInput(Guid RequestId, string SubjectId, string IndexingStatus,
    QuestionReference[] QuestionRefs, string? Publisher = null, string? Edition = null, string? SetLabel = null,
    string? ChosenPaperId = null, PageIssue[]? PageIssues = null);
public sealed record StartSessionInput(Guid RequestId, string PaperId, string? SessionId = null, int? ExpectedSessionVersion = null);
public sealed record UpdateProgressInput(Guid RequestId, string SessionId, int ExpectedSessionVersion,
    string QuestionId, string Stage, int? ExpectedProgressVersion = null, string? Feedback = null, string? Correction = null);
public sealed record SetSessionStateInput(Guid RequestId, string SessionId, int ExpectedSessionVersion, string TargetState);

public sealed record StudySubject(string Id, string Name);
public sealed record StudySession(string Id, string PaperId, string PaperLabel, string State, int SessionVersion,
    string? CheckpointQuestionId, long ElapsedActiveMs, string? IntervalStartAt);
public sealed record StudyQuestion(string Id, string Key, string? SourceLocator, int? MarksPossible, bool Compulsory,
    string? Stage, int? ProgressVersion, string? Feedback, string? Correction);
public sealed record StudyPaper(string Id, string SubjectId, string SetLabel, string IndexingStatus);
public sealed record StudyContext(StudySubject[] Subjects, StudySession? Session, StudyQuestion[] Questions,
    string? NextCursor, StudyPaper[] Papers, StudyChapter[] Chapters, StudyRetest[] Retests, ChapterRevision? Revision);
public sealed record RegisteredPaper(string PaperId, string DedupOutcome, int IndexedCount, string IndexingStatus);
public sealed record SavedProgress(string CheckpointQuestionId, int SessionVersion, int ProgressVersion);
public sealed record StudyFailure(string Code, string Message);
public sealed record StudyReply(long Revision, JsonElement? Data, StudyFailure? Error);
