using Companion.Contracts.Study;

namespace Companion.Contracts.Local;

public static class ReviewOperations
{
    public const string Overview = "review_overview";
    public const string SaveChapter = "save_chapter";
    public const string ResolveNote = "resolve_pending_note";
    public const string ConfirmNotebook = "confirm_notebook";
    public const string MergeConcepts = "merge_concepts";
    public const string LinkTopic = "link_topic";
    public const string SaveExam = "save_calendar_exam";
}

public sealed record ReviewOverview(StudySubject[] Subjects, StudyChapter[] Chapters, PendingNote[] Pending,
    MistakeReview[] Mistakes, StudyRetest[] Retests, ExamEntry[] Exams, PracticePaperProgress[] Papers);
public sealed record PendingNote(string Id, string SubjectId, string Title, string NoteText);
public sealed record MistakeReview(string Category, string? MissedPoint, string Correction,
    string Subject, string Paper, string Assistance, string? RetestDue, string? RetestState);
public sealed record PracticePaperProgress(string Paper, string Subject, string IndexingStatus, int Questions, int Completed,
    int GuidedAttempts, int IndependentAttempts);
public sealed record SaveChapterInput(Guid RequestId, string SubjectId, string Title, string[] Topics);
public sealed record ResolveNoteInput(Guid RequestId, string PendingId, string ChapterId);
public sealed record ConfirmNotebookInput(Guid RequestId, string ConceptId, string Page);
public sealed record SaveExamInput(Guid RequestId, string SubjectId, string Name, string? Report, string? Read,
    string Write, string End, string Source);
public sealed record ExamEntry(string Subject, string Name, string? Report, string? Read, string Write, string End, string Source);
public sealed record ReviewId(string Id);

public sealed record MergeConceptsInput(Guid RequestId, string SourceId, string TargetId);
public sealed record TopicLinkInput(Guid RequestId, string ConceptId, string QuestionId, string TopicId);
