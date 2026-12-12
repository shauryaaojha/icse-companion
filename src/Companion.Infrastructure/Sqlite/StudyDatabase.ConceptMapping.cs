using Companion.Contracts.Local;
using Companion.Contracts.Study;
using Microsoft.Data.Sqlite;

namespace Companion.Infrastructure.Sqlite;

public sealed partial class StudyDatabase
{
    private StudyReply MergeConcepts(MergeConceptsInput input) => Write(ReviewOperations.MergeConcepts, input.RequestId, input, (c, tx) =>
    {
        long source = ParseId(input.SourceId, "sourceId");
        long target = ParseId(input.TargetId, "targetId");
        Require(source != target, "INVALID_INPUT", "Choose two different concepts.");
        var sourceEntry = ActiveConcept(c, tx, source);
        var targetEntry = ActiveConcept(c, tx, target);
        Require(sourceEntry.Chapter == targetEntry.Chapter, "INVALID_INPUT", "Choose concepts within the same chapter.");

        var from = ("$from", (object)source);
        var into = ("$into", (object)target);
        Run(c, tx, """
            INSERT OR IGNORE INTO concept_source(concept_id,question_id)
            SELECT $into,question_id FROM concept_source WHERE concept_id=$from;
            """, from, into);
        Run(c, tx, """
            INSERT OR IGNORE INTO concept_variation(concept_id,question_id,variation_key,note_text)
            SELECT $into,question_id,variation_key,note_text FROM concept_variation WHERE concept_id=$from;
            """, from, into);
        if (sourceEntry.Note != targetEntry.Note)
        {
            Run(c, tx, """
                INSERT OR IGNORE INTO concept_variation(concept_id,question_id,variation_key,note_text)
                SELECT $into,question_id,$key,$note FROM concept_source WHERE concept_id=$from ORDER BY question_id LIMIT 1;
                """, from, into, ("$key", NoteKey(sourceEntry.Note)), ("$note", sourceEntry.Note));
        }

        Run(c, tx, """
            INSERT OR IGNORE INTO concept_notebook(concept_id,page_label,handwritten_at)
            SELECT $into,page_label,handwritten_at FROM concept_notebook WHERE concept_id=$from;
            """, from, into);
        Run(c, tx, "UPDATE mistake SET concept_id=$into WHERE concept_id=$from;", from, into);
        Run(c, tx, "UPDATE retest SET concept_id=$into WHERE concept_id=$from;", from, into);
        Run(c, tx, "UPDATE concept SET merged_into_id=$into WHERE id=$from OR merged_into_id=$from;", from, into);
        return new ReviewId(Id(target));
    });

    private StudyReply LinkTopic(TopicLinkInput input) => Write(ReviewOperations.LinkTopic, input.RequestId, input, (c, tx) =>
    {
        long question = ParseId(input.QuestionId, "questionId");
        long concept = ParseId(input.ConceptId, "conceptId");
        long topic = ParseId(input.TopicId, "topicId");
        var entry = ActiveConcept(c, tx, concept);
        Require(OptionalScalar(c, tx, """
            SELECT 1 FROM syllabus_topic st CROSS JOIN concept_source source
            WHERE st.id=$topic AND st.chapter_id=$chapter AND source.concept_id=$concept AND source.question_id=$question;
            """, ("$chapter", entry.Chapter), ("$concept", concept), ("$question", question), ("$topic", topic))
            is not null, "INVALID_INPUT", "Choose an attached question and a syllabus topic from the same chapter.");
        Run(c, tx, "INSERT OR IGNORE INTO question_topic VALUES($question,$topic);", ("$question", question), ("$topic", topic));
        return new ReviewId(input.TopicId);
    });

    private static (long Chapter, string Note) ActiveConcept(SqliteConnection c, SqliteTransaction tx, long id)
    {
        using var command = Command(c, tx, """
            SELECT x.chapter_id,x.note_text FROM concept x JOIN chapter ch ON ch.id=x.chapter_id
            JOIN enrollment e ON e.subject_id=ch.subject_id AND e.student_id=1
            WHERE x.id=$id AND x.merged_into_id IS NULL AND e.is_active=1;
            """, ("$id", id));
        using var row = command.ExecuteReader();
        Require(row.Read(), "NOT_FOUND", "An active registered concept was not found.");
        return (row.GetInt64(0), row.GetString(1));
    }

    private static ConceptQuestion[] ConceptQuestions(SqliteConnection c, SqliteTransaction tx, long id)
    {
        using var query = Command(c, tx, """
            SELECT q.id,p.set_label,q.question_key FROM concept_source cs JOIN question q ON q.id=cs.question_id
            JOIN paper p ON p.id=q.paper_id WHERE cs.concept_id=$id AND p.purpose='practice' ORDER BY q.id LIMIT 100;
            """, ("$id", id));
        using var rows = query.ExecuteReader();
        var questions = new List<ConceptQuestion>();
        while (rows.Read())
            questions.Add(new(Id(rows, 0), $"{rows.GetString(1)} · {rows.GetString(2)}"));
        return [.. questions];
    }

    private static ChapterTopic[] ChapterTopics(SqliteConnection c, SqliteTransaction tx, long chapter)
    {
        using var query = Command(c, tx, """
            SELECT id,title FROM syllabus_topic WHERE chapter_id=$chapter ORDER BY topic_key LIMIT 100;
            """, ("$chapter", chapter));
        using var rows = query.ExecuteReader();
        var topics = new List<ChapterTopic>();
        while (rows.Read())
            topics.Add(new(Id(rows, 0), rows.GetString(1)));
        return [.. topics];
    }
}
