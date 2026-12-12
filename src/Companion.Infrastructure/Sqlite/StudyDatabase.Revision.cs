using System.Globalization;
using Companion.Contracts.Study;
using Microsoft.Data.Sqlite;

namespace Companion.Infrastructure.Sqlite;

public sealed partial class StudyDatabase
{
    private StudyReply SaveConcept(ConceptInput input) =>
        Write(RevisionOperations.SaveConcept, input.RequestId, input, (c, tx) =>
        {
            long subject = ParseId(input.SubjectId, "subjectId");
            long question = ParseId(input.SourceQuestionId, "sourceQuestionId");
            Require(OptionalScalar(c, tx, """
                SELECT 1 FROM question q JOIN paper p ON p.id=q.paper_id
                JOIN enrollment e ON e.subject_id=p.subject_id AND e.student_id=1 AND e.is_active=1
                WHERE q.id=$question AND p.subject_id=$subject AND p.purpose='practice';
                """, ("$question", question), ("$subject", subject)) is not null, "NOT_FOUND", "Practice question was not found in this subject.");
            Require(Clean(input.NoteText, 4000, "noteText") is not null, "INVALID_INPUT", "Note text is required.");
            string note = input.NoteText;
            string? title = Clean(input.Title, 160, "title");
            string? variation = Clean(input.Variation, 1000, "variation");
            string? page = Clean(input.NotebookPage, 80, "notebookPage");
            long? chapter = input.ChapterId is null ? null : ParseId(input.ChapterId, "chapterId");
            long? concept = input.ConceptId is null ? null : ParseId(input.ConceptId, "conceptId");
            if (concept is not null)
            {
                using var lookup = Command(c, tx, """
                    SELECT x.chapter_id,COALESCE(x.merged_into_id,x.id) FROM concept x JOIN chapter ch ON ch.id=x.chapter_id
                    WHERE x.id=$concept AND ch.subject_id=$subject;
                    """, ("$concept", concept.Value), ("$subject", subject));
                using var match = lookup.ExecuteReader();
                Require(match.Read() && (chapter is null || chapter == match.GetInt64(0)), "NOT_FOUND", "Concept does not belong to the selected chapter or subject.");
                chapter = match.GetInt64(0);
                concept = match.GetInt64(1);
            }

            if (chapter is null)
            {
                Require(title is not null, "INVALID_INPUT", "Provide a concept title for the pending note.");
                long pending = (long)RunScalar(c, tx, """
                    INSERT INTO pending_mapping(subject_id,question_id,title,note_text,variation,notebook_page)
                    VALUES($subject,$question,$title,$note,$variation,$page) RETURNING id;
                    """, ("$subject", subject), ("$question", question), ("$title", title!), ("$note", note), ("$variation", Db(variation)), ("$page", Db(page)));
                return new ConceptSaved(null, Id(pending), false, 0, 0, "pending", note, false);
            }

            Require(OptionalScalar(c, tx, """
                SELECT 1 FROM chapter WHERE id=$chapter AND subject_id=$subject;
                """, ("$chapter", chapter.Value), ("$subject", subject)) is not null, "NOT_FOUND", "Chapter is outside this subject.");

            string status = "existing";
            if (concept is null)
            {
                Require(title is not null, "INVALID_INPUT", "Provide a title for a new concept.");
                string key = NoteKey(title!);
                concept = (long?)OptionalScalar(c, tx, """
                    SELECT COALESCE(merged_into_id,id) FROM concept WHERE chapter_id=$chapter AND title_key=$key;
                    """, ("$chapter", chapter.Value), ("$key", key));
                if (concept is null)
                {
                    concept = (long)RunScalar(c, tx, """
                        INSERT INTO concept(chapter_id,title_key,title,note_text) VALUES($chapter,$key,$title,$note) RETURNING id;
                        """, ("$chapter", chapter.Value), ("$key", key), ("$title", title!), ("$note", note));
                    status = "saved";
                }
            }

            long conceptId = concept.Value;
            bool added = OptionalScalar(c, tx, """
                INSERT INTO concept_source VALUES($concept,$question) ON CONFLICT DO NOTHING RETURNING concept_id;
                """, ("$concept", conceptId), ("$question", question)) is not null;
            if (variation is not null)
            {
                Run(c, tx, """
                    INSERT INTO concept_variation(concept_id,question_id,variation_key,note_text)
                    VALUES($concept,$question,$key,$note) ON CONFLICT DO NOTHING;
                    """, ("$concept", conceptId), ("$question", question), ("$key", NoteKey(variation)), ("$note", variation));
            }

            if (page is not null)
                Run(c, tx, """
                    INSERT INTO concept_notebook(concept_id,page_label) VALUES($concept,$page) ON CONFLICT DO NOTHING;
                    """, ("$concept", conceptId), ("$page", page));

            string canonical = (string)RunScalar(c, tx, "SELECT note_text FROM concept WHERE id=$concept;", ("$concept", conceptId));
            var counts = SourceCounts(c, tx, conceptId);
            bool handwritten = OptionalScalar(c, tx, """
                SELECT 1 FROM concept_notebook WHERE concept_id=$concept AND handwritten_at IS NOT NULL;
                """, ("$concept", conceptId)) is not null;
            return new ConceptSaved(Id(conceptId), null, added, counts.Questions, counts.Papers, status, canonical, handwritten);
        });

    private StudyReply ReadChapterRevision(ChapterRevisionInput input)
    {
        using var c = Open();
        using var tx = c.BeginTransaction(deferred: true);
        ChapterRevision data = LoadChapter(c, tx, input, 0);
        return Success(Revision(c, tx), data);
    }

    private static ChapterRevision LoadChapter(SqliteConnection c, SqliteTransaction tx, ChapterRevisionInput input, long subject)
    {
        long chapter = ParseId(input.ChapterId, "chapterId");
        long cursor = input.Cursor is null ? 0 : ParseId(input.Cursor, "cursor");
        string? title = (string?)OptionalScalar(c, tx, """
            SELECT ch.title FROM chapter ch JOIN enrollment e ON e.subject_id=ch.subject_id AND e.student_id=1
            WHERE ch.id=$chapter AND e.is_active=1 AND ($subject=0 OR ch.subject_id=$subject);
            """, ("$chapter", chapter), ("$subject", subject));
        Require(title is not null, "NOT_FOUND", "Registered chapter was not found.");

        var entries = new List<(long Id, string Title, string Note, string? Page, bool Handwritten)>();
        using (var command = Command(c, tx, """
            SELECT x.id,x.title,x.note_text,n.page_label,n.handwritten_at
            FROM concept x LEFT JOIN concept_notebook n ON n.concept_id=x.id
            WHERE x.chapter_id=$chapter AND x.merged_into_id IS NULL AND x.id>$cursor ORDER BY x.id LIMIT 101;
            """, ("$chapter", chapter), ("$cursor", cursor)))
        using (var rows = command.ExecuteReader())
        {
            while (rows.Read())
                entries.Add((rows.GetInt64(0), rows.GetString(1), rows.GetString(2), Text(rows, 3), !rows.IsDBNull(4)));
        }

        string? nextCursor = entries.Count > 100 ? Id(entries[99].Id) : null;
        var results = new List<ConceptRevision>();
        foreach (var entry in entries.Take(100))
        {
            var counts = SourceCounts(c, tx, entry.Id);
            string[] variations = Strings(c, tx, """
                SELECT note_text FROM concept_variation WHERE concept_id=$id ORDER BY id LIMIT 100;
                """, ("$id", entry.Id));
            string? due = (string?)OptionalScalar(c, tx, """
                SELECT due_at FROM retest WHERE concept_id=$id AND state='due' ORDER BY due_at LIMIT 1;
                """, ("$id", entry.Id));
            StudyAttempt? independent = FindAttempt(c, tx, """
                WHERE a.assistance='independent' AND
                  (EXISTS (SELECT 1 FROM concept_source cs WHERE cs.question_id=a.question_id AND cs.concept_id=$id)
                   OR EXISTS (SELECT 1 FROM retest r WHERE r.id=a.retest_id AND r.concept_id=$id))
                ORDER BY a.submitted_at DESC,a.id DESC LIMIT 1;
                """, ("$id", entry.Id));
            string[] aliases = Strings(c, tx, "SELECT title FROM concept WHERE merged_into_id=$id ORDER BY title;", ("$id", entry.Id));
            results.Add(new(Id(entry.Id), entry.Title, entry.Note, counts.Questions, counts.Papers, variations,
                entry.Page, entry.Handwritten, independent, due, aliases, ConceptQuestions(c, tx, entry.Id)));
        }

        string[] uncovered = Strings(c, tx, """
            SELECT st.title FROM syllabus_topic st WHERE st.chapter_id=$chapter AND NOT EXISTS (
                SELECT 1 FROM question_topic qt JOIN question_progress qp ON qp.question_id=qt.question_id
                JOIN paper p ON p.id=qp.paper_id WHERE qt.topic_id=st.id AND qp.stage='completed' AND p.purpose='practice'
            ) ORDER BY st.topic_key LIMIT 100;
            """, ("$chapter", chapter));
        return new(input.ChapterId, title!, [.. results], uncovered, nextCursor, ChapterTopics(c, tx, chapter));
    }

    private static StudyChapter[] ListChapters(SqliteConnection c, SqliteTransaction tx, long subject)
    {
        using var cmd = Command(c, tx, """
            SELECT ch.id,ch.subject_id,ch.title FROM chapter ch
            JOIN enrollment e ON e.subject_id=ch.subject_id AND e.student_id=1 AND e.is_active=1
            WHERE ($subject=0 OR ch.subject_id=$subject) ORDER BY ch.subject_id,ch.chapter_key LIMIT 100;
            """, ("$subject", subject));
        using var rows = cmd.ExecuteReader();
        var chapters = new List<StudyChapter>();
        while (rows.Read())
            chapters.Add(new(Id(rows, 0), Id(rows, 1), rows.GetString(2)));
        return [.. chapters];
    }

    private static (int Questions, int Papers) SourceCounts(SqliteConnection c, SqliteTransaction tx, long id)
    {
        using var cmd = Command(c, tx, """
            SELECT COUNT(*),COUNT(DISTINCT q.paper_id) FROM concept_source cs
            JOIN question q ON q.id=cs.question_id WHERE cs.concept_id=$id;
            """, ("$id", id));
        using var row = cmd.ExecuteReader();
        row.Read();
        return (row.GetInt32(0), row.GetInt32(1));
    }

    private static string[] Strings(SqliteConnection c, SqliteTransaction? tx, string sql, params (string, object)[] parameters)
    {
        using var cmd = Command(c, tx, sql, parameters);
        using var rows = cmd.ExecuteReader();
        var values = new List<string>();
        while (rows.Read())
            values.Add(rows.GetString(0));
        return [.. values];
    }

    private static string Id(long id) => id.ToString(CultureInfo.InvariantCulture);
    private static string NoteKey(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();
}
