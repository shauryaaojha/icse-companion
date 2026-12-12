using System.Globalization;
using Companion.Contracts.Local;
using Companion.Contracts.Study;
using Microsoft.Data.Sqlite;

namespace Companion.Infrastructure.Sqlite;

public sealed partial class StudyDatabase
{
    private StudyReply ReviewDashboard()
    {
        using var c = Open();
        using var tx = c.BeginTransaction(deferred: true);
        var subjects = Rows(c, tx, """
            SELECT s.id,s.display_name FROM enrollment e JOIN subject s ON s.id=e.subject_id
            WHERE e.student_id=1 AND e.is_active=1 ORDER BY s.display_name;
            """, row => new StudySubject(Id(row, 0), row.GetString(1)));
        var pending = Rows(c, tx, """
            SELECT p.id,p.subject_id,COALESCE(p.title,'Untitled note'),p.note_text
            FROM pending_mapping p JOIN enrollment e ON e.subject_id=p.subject_id
            WHERE e.student_id=1 AND e.is_active=1 ORDER BY p.id LIMIT 100;
            """, row => new PendingNote(Id(row, 0), Id(row, 1), row.GetString(2), row.GetString(3)));
        var mistakes = Rows(c, tx, """
            SELECT m.category,m.missed_point,m.correction,s.display_name,p.set_label,a.assistance,r.due_at,r.state
            FROM mistake m JOIN attempt a ON a.id=m.attempt_id JOIN session t ON t.id=a.session_id
            JOIN paper p ON p.id=t.paper_id JOIN subject s ON s.id=p.subject_id
            LEFT JOIN retest r ON r.id=(SELECT id FROM retest WHERE mistake_id=m.id ORDER BY id DESC LIMIT 1)
            JOIN enrollment e ON e.student_id=t.student_id AND e.subject_id=s.id
            WHERE e.student_id=1 AND e.is_active=1 AND p.purpose='practice'
            ORDER BY a.submitted_at DESC,m.id DESC LIMIT 100;
            """, row => new MistakeReview(row.GetString(0), Text(row, 1), row.GetString(2), row.GetString(3),
                row.GetString(4), row.GetString(5), Text(row, 6), Text(row, 7)));
        var exams = Rows(c, tx, """
            SELECT s.display_name,x.paper_code,x.report_at,x.reading_at,x.writing_at,x.ends_at,x.source
            FROM exam_paper x JOIN subject s ON s.id=x.subject_id JOIN enrollment e ON e.subject_id=s.id
            WHERE e.student_id=1 AND e.is_active=1 ORDER BY x.writing_at,x.id;
            """, row => new ExamEntry(row.GetString(0), row.GetString(1), Text(row, 2), Text(row, 3),
                row.GetString(4), row.GetString(5), row.GetString(6)));
        var papers = Rows(c, tx, """
            SELECT p.set_label,s.display_name,p.indexing_status,
              (SELECT COUNT(*) FROM question q WHERE q.paper_id=p.id),
              (SELECT COUNT(DISTINCT q.question_id) FROM question_progress q WHERE q.paper_id=p.id AND q.stage='completed'),
              (SELECT COUNT(*) FROM attempt a JOIN session ss ON ss.id=a.session_id WHERE ss.paper_id=p.id AND a.assistance='guided'),
              (SELECT COUNT(*) FROM attempt a JOIN session ss ON ss.id=a.session_id WHERE ss.paper_id=p.id AND a.assistance='independent')
            FROM paper p JOIN subject s ON s.id=p.subject_id JOIN enrollment e ON e.subject_id=s.id
            WHERE e.student_id=1 AND e.is_active=1 AND p.purpose='practice'
            ORDER BY s.display_name,p.id DESC LIMIT 100;
            """, row => new PracticePaperProgress(row.GetString(0), row.GetString(1), row.GetString(2),
                row.GetInt32(3), row.GetInt32(4), row.GetInt32(5), row.GetInt32(6)));
        return Success(Revision(c, tx), new ReviewOverview(subjects, ListChapters(c, tx, 0), pending, mistakes,
            DueRetests(c, tx, 0), exams, papers));
    }

    private StudyReply SaveChapter(SaveChapterInput input) => Write(ReviewOperations.SaveChapter, input.RequestId, input, (c, tx) =>
    {
        long subject = ActiveSubject(c, tx, input.SubjectId);
        string title = RequiredText(input.Title, 160, "chapter title");
        Require(input.Topics is { Length: <= 100 }, "INVALID_INPUT", "Supply at most 100 syllabus topics.");
        long id = (long)RunScalar(c, tx, """
            INSERT INTO chapter(subject_id,chapter_key,title) VALUES($subject,$key,$title)
            ON CONFLICT(subject_id,chapter_key) DO UPDATE SET title=excluded.title RETURNING id;
            """, ("$subject", subject), ("$key", NoteKey(title)), ("$title", title));
        foreach (string value in input.Topics!)
        {
            string topic = RequiredText(value, 160, "syllabus topic");
            Run(c, tx, """
                INSERT INTO syllabus_topic(chapter_id,topic_key,title) VALUES($chapter,$key,$title)
                ON CONFLICT(chapter_id,topic_key) DO UPDATE SET title=excluded.title;
                """, ("$chapter", id), ("$key", NoteKey(topic)), ("$title", topic));
        }
        return new ReviewId(Id(id));
    });

    private StudyReply ResolveNote(ResolveNoteInput input) => Write(ReviewOperations.ResolveNote, input.RequestId, input, (c, tx) =>
    {
        long pending = ParseId(input.PendingId, "pendingId");
        long chapter = ParseId(input.ChapterId, "chapterId");
        using var query = Command(c, tx, """
            SELECT p.question_id,p.title,p.note_text,p.variation,p.notebook_page
            FROM pending_mapping p JOIN chapter ch ON ch.subject_id=p.subject_id
            JOIN enrollment e ON e.subject_id=p.subject_id AND e.student_id=1
            WHERE p.id=$pending AND ch.id=$chapter AND e.is_active=1;
            """, ("$pending", pending), ("$chapter", chapter));
        long question;
        string title;
        string note;
        string? variation, page;
        using (var row = query.ExecuteReader())
        {
            Require(row.Read(), "NOT_FOUND", "Select a pending note and chapter in the same registered subject.");
            question = row.GetInt64(0);
            title = row.GetString(1);
            note = row.GetString(2);
            variation = Text(row, 3);
            page = Text(row, 4);
        }
        var key = ("$key", (object)NoteKey(title));
        long conceptId = (long)RunScalar(c, tx, """
            INSERT INTO concept(chapter_id,title_key,title,note_text) VALUES($chapter,$key,$title,$note)
            ON CONFLICT(chapter_id,title_key) DO UPDATE SET title_key=excluded.title_key RETURNING COALESCE(merged_into_id,id);
            """, ("$chapter", chapter), key, ("$title", title), ("$note", note));
        Run(c, tx, "INSERT INTO concept_source VALUES($concept,$question) ON CONFLICT DO NOTHING;",
            ("$concept", conceptId), ("$question", question));
        if (variation is not null)
            Run(c, tx, """
                INSERT INTO concept_variation(concept_id,question_id,variation_key,note_text)
                VALUES($id,$question,$key,$note) ON CONFLICT DO NOTHING;
                """, ("$id", conceptId), ("$question", question), ("$key", NoteKey(variation)), ("$note", variation));
        if (page is not null)
            Run(c, tx, """
                INSERT INTO concept_notebook(concept_id,page_label) VALUES($id,$page) ON CONFLICT DO NOTHING;
                """, ("$id", conceptId), ("$page", page));
        Run(c, tx, "DELETE FROM pending_mapping WHERE id=$id;", ("$id", pending));
        return new ReviewId(Id(conceptId));
    });

    private StudyReply ConfirmNotebook(ConfirmNotebookInput input) => Write(ReviewOperations.ConfirmNotebook, input.RequestId, input, (c, tx) =>
    {
        long id = ParseId(input.ConceptId, "conceptId");
        Require(OptionalScalar(c, tx, """
            SELECT 1 FROM concept x JOIN chapter ch ON ch.id=x.chapter_id
            JOIN enrollment e ON e.subject_id=ch.subject_id
            WHERE x.id=$id AND e.student_id=1 AND e.is_active=1;
            """, ("$id", id)) is not null, "NOT_FOUND", "Concept was not found.");
        string page = RequiredText(input.Page, 80, "notebook page");
        Run(c, tx, """
            INSERT INTO concept_notebook VALUES($id,$page,$at)
            ON CONFLICT(concept_id) DO UPDATE SET page_label=excluded.page_label,handwritten_at=excluded.handwritten_at;
            """, ("$id", id), ("$page", page), ("$at", DateTimeOffset.UtcNow.ToString("O")));
        return new ReviewId(Id(id));
    });

    private StudyReply SaveExam(SaveExamInput input) => Write(ReviewOperations.SaveExam, input.RequestId, input, (c, tx) =>
    {
        long subject = ActiveSubject(c, tx, input.SubjectId);
        string name = RequiredText(input.Name, 100, "exam paper");
        string source = RequiredText(input.Source, 300, "verified source");
        DateTimeOffset? report = ExamTime(input.Report, false);
        DateTimeOffset? read = ExamTime(input.Read, false);
        DateTimeOffset write = ExamTime(input.Write, true)!.Value;
        DateTimeOffset end = ExamTime(input.End, true)!.Value;
        Require(end > write && (read is null || read <= write) && (report is null || report <= (read ?? write)),
            "INVALID_INPUT", "Use chronological reporting, reading, writing and end times.");
        long id = (long)RunScalar(c, tx, """
            INSERT INTO exam_paper(subject_id,paper_code,report_at,reading_at,writing_at,ends_at,source,verified_at)
            VALUES($subject,$name,$report,$read,$write,$end,$source,$now)
            ON CONFLICT(subject_id,paper_code) DO UPDATE SET report_at=excluded.report_at,reading_at=excluded.reading_at,
                writing_at=excluded.writing_at,ends_at=excluded.ends_at,source=excluded.source,verified_at=excluded.verified_at
            RETURNING id;
            """, ("$subject", subject), ("$name", name), ("$report", Db(report?.ToString("O"))),
            ("$read", Db(read?.ToString("O"))), ("$write", write.ToString("O")), ("$end", end.ToString("O")),
            ("$source", source), ("$now", DateTimeOffset.UtcNow.ToString("O")));
        return new ReviewId(Id(id));
    });

    private static DateTimeOffset? ExamTime(string? value, bool required)
    {
        if (string.IsNullOrWhiteSpace(value) && !required)
            return null;
        Require(DateTime.TryParseExact(value, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out DateTime local), "INVALID_INPUT", "Use YYYY-MM-DD HH:mm in India Standard Time.");
        return new DateTimeOffset(local, TimeSpan.FromMinutes(330)).ToUniversalTime();
    }

    private static long ActiveSubject(SqliteConnection c, SqliteTransaction tx, string input)
    {
        long subject = ParseId(input, "subjectId");
        Require(OptionalScalar(c, tx, "SELECT 1 FROM enrollment WHERE student_id=1 AND subject_id=$id AND is_active=1;",
            ("$id", subject)) is not null, "NOT_FOUND", "Registered subject was not found.");
        return subject;
    }

    private static string RequiredText(string? value, int max, string field) =>
        Clean(value, max, field) ?? throw new StudyException("INVALID_INPUT", $"Enter {field}.");

    private static T[] Rows<T>(SqliteConnection c, SqliteTransaction tx, string sql, Func<SqliteDataReader,T> project)
    {
        using var command = Command(c, tx, sql);
        using var reader = command.ExecuteReader();
        var results = new List<T>();
        while (reader.Read())
            results.Add(project(reader));
        return [.. results];
    }
}
