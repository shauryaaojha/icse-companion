using Companion.Contracts.Study;
using Microsoft.Data.Sqlite;

namespace Companion.Infrastructure.Sqlite;

public sealed partial class StudyDatabase
{
    private StudyReply RecordAttempt(AttemptInput input) =>
        Write(RevisionOperations.RecordAttempt, input.RequestId, input, (c, tx) =>
        {
            long sessionId = ParseId(input.SessionId, "sessionId");
            StudySession session = LookupSession(c, tx, sessionId);
            Require(session.State == "active" && session.SessionVersion == input.ExpectedSessionVersion,
                "STALE_STATE", "Read the active session before writing an attempt.");
            Require(input.Assistance is "guided" or "independent" && input.HintCount is >= 0 and <= 100,
                "INVALID_INPUT", "Invalid assistance or hint count.");
            Require(input.Assistance != "independent" || (input.HintCount == 0 && !input.ModelAnswerSeen),
                "INVALID_INPUT", "Hints or prior model answer exposure make this a guided attempt.");
            Require(input.Outcome is "correct" or "partial" or "incorrect" or "unscored",
                "INVALID_INPUT", "Invalid attempt outcome.");
            Require(input.ElapsedMs is null or >= 0 and <= 86_400_000, "INVALID_INPUT", "Invalid attempt duration.");
            Require(input.Mistakes is null or { Length: <= 20 }, "INVALID_INPUT", "Supply at most 20 mistakes.");

            string? rubric = Clean(input.RubricSource, 300, "rubricSource");
            int? earned = Marks(input.Earned);
            int? possible = Marks(input.Possible);
            Require((earned is null && possible is null) ||
                (earned is not null && possible > 0 && earned <= possible && rubric is not null && input.Outcome != "unscored"),
                "INVALID_INPUT", "Marks require a valid denominator, outcome and rubric source.");

            long paper = ParseId(session.PaperId, "paperId");
            long subject = (long)RunScalar(c, tx, "SELECT subject_id FROM paper WHERE id=$paper;", ("$paper", paper));
            long? question = input.QuestionId is null ? null : ParseId(input.QuestionId, "questionId");
            long? retest = input.RetestId is null ? null : ParseId(input.RetestId, "retestId");
            Require(question is not null || retest is not null, "INVALID_INPUT", "Provide a question or retest ID.");
            if (question is not null)
                Require(OptionalScalar(c, tx, "SELECT 1 FROM question WHERE id=$id AND paper_id=$paper;",
                    ("$id", question.Value), ("$paper", paper)) is not null, "NOT_FOUND", "Question is not on this paper.");
            if (retest is not null)
            {
                Require(OptionalScalar(c, tx, """
                    SELECT 1 FROM retest r JOIN mistake m ON m.id=r.mistake_id
                    JOIN attempt a ON a.id=m.attempt_id JOIN session s ON s.id=a.session_id
                    JOIN paper p ON p.id=s.paper_id
                    WHERE r.id=$id AND r.state='due' AND s.student_id=1 AND p.purpose='practice' AND p.subject_id=$subject
                      AND ($question IS NULL OR a.question_id IS NULL OR a.question_id<>$question);
                    """, ("$id", retest.Value), ("$subject", subject), ("$question", Db(question))) is not null,
                    "NOT_FOUND", "Open retest was not found, or its original question was reused.");
            }

            string? feedback = Clean(input.Feedback, 1000, "feedback");
            string now = DateTimeOffset.UtcNow.ToString("O");
            long id = (long)RunScalar(c, tx, """
                INSERT INTO attempt(session_id,question_id,retest_id,assistance,hint_count,outcome,elapsed_ms,
                  earned_hundredths,possible_hundredths,rubric_source,feedback,submitted_at)
                VALUES($session,$question,$retest,$assistance,$hints,$outcome,$elapsed,$earned,$possible,$rubric,$feedback,$now)
                RETURNING id;
                """, ("$session", sessionId), ("$question", Db(question)), ("$retest", Db(retest)), ("$assistance", input.Assistance),
                ("$hints", input.HintCount), ("$outcome", input.Outcome), ("$elapsed", Db(input.ElapsedMs)), ("$earned", Db(earned)),
                ("$possible", Db(possible)), ("$rubric", Db(rubric)), ("$feedback", Db(feedback)), ("$now", now));

            var mistakes = new List<string>();
            foreach (MistakeInput? mistake in input.Mistakes ?? [])
            {
                Require(mistake is not null, "INVALID_INPUT", "Mistake is missing.");
                string? category = Clean(mistake!.Category, 100, "mistake category");
                string? correction = Clean(mistake.Correction, 1000, "mistake correction");
                string? missed = Clean(mistake.MissedPoint, 300, "missed scoring point");
                Require(category is not null && correction is not null, "INVALID_INPUT", "Provide the mistake category and correction.");
                long? concept = ValidateConcept(c, tx, mistake.ConceptId, subject);
                long mistakeId = (long)RunScalar(c, tx, """
                    INSERT INTO mistake(attempt_id,concept_id,category,missed_point,correction)
                    VALUES($attempt,$concept,$category,$point,$correction) RETURNING id;
                    """, ("$attempt", id), ("$concept", Db(concept)), ("$category", category!),
                    ("$point", Db(missed)), ("$correction", correction!));
                mistakes.Add(Id(mistakeId));
            }

            if (question is not null)
            {
                string stage = input.Outcome switch
                {
                    "correct" => "completed",
                    "unscored" => "guided",
                    _ => "needs_review"
                };
                Run(c, tx, """
                    INSERT INTO question_progress(paper_id,session_id,question_id,stage,feedback)
                    VALUES($paper,$session,$question,$stage,$feedback)
                    ON CONFLICT(session_id,question_id) DO UPDATE SET stage=excluded.stage,
                        version=question_progress.version+1,feedback=COALESCE(excluded.feedback,question_progress.feedback);
                    """, ("$paper", paper), ("$session", sessionId), ("$question", question.Value),
                    ("$stage", stage), ("$feedback", Db(feedback)));
            }

            if (retest is not null && input.Assistance == "independent" && input.Outcome != "unscored")
                Run(c, tx, "UPDATE retest SET state='completed' WHERE id=$id;", ("$id", retest.Value));

            Run(c, tx, """
                UPDATE session SET checkpoint_question_id=COALESCE($question,checkpoint_question_id),
                    version=version+1,updated_at=$now WHERE id=$session;
                """, ("$question", Db(question)), ("$now", now), ("$session", sessionId));
            var attempt = new StudyAttempt(Id(id), input.Assistance, input.Outcome, input.HintCount, input.Earned,
                input.Possible, rubric, feedback, now, input.ElapsedMs);
            return new AttemptSaved(attempt, session.SessionVersion + 1, [.. mistakes]);
        });

    private StudyReply ScheduleRetest(RetestInput input) =>
        Write(RevisionOperations.ScheduleRetest, input.RequestId, input, (c, tx) =>
        {
            long mistake = ParseId(input.MistakeId, "mistakeId");
            var source = ReadRetestSource(c, tx, mistake);
            long? concept = ValidateConcept(c, tx, input.ConceptId, source.Subject) ?? source.Concept;
            string? fresh = Clean(input.FreshReference, 600, "freshReference");
            int delay = input.SuggestedDelayDays ?? 2;
            Require(fresh is not null && delay is >= 0 and <= 365, "INVALID_INPUT", "Provide a fresh reference and a delay of 0 to 365 days.");

            StudyRetest? existing = ReadPendingRetest(c, tx, mistake);
            if (existing is not null)
                return existing;

            string due = DateTimeOffset.UtcNow.AddDays(delay).ToString("O");
            long id = (long)RunScalar(c, tx, """
                INSERT INTO retest(mistake_id,concept_id,fresh_reference,due_at,state)
                VALUES($mistake,$concept,$fresh,$due,'due') RETURNING id;
                """, ("$mistake", mistake), ("$concept", Db(concept)), ("$fresh", fresh!), ("$due", due));
            return new StudyRetest(Id(id), due, "due", fresh!);
        });

    private static StudyRetest[] DueRetests(SqliteConnection c, SqliteTransaction tx, long subject)
    {
        using var cmd = Command(c, tx, """
            SELECT r.id,r.due_at,r.state,r.fresh_reference FROM retest r
            JOIN mistake m ON m.id=r.mistake_id JOIN attempt a ON a.id=m.attempt_id
            JOIN session s ON s.id=a.session_id JOIN paper p ON p.id=s.paper_id
            JOIN enrollment e ON e.subject_id=p.subject_id AND e.student_id=1 AND e.is_active=1
            WHERE s.student_id=1 AND p.purpose='practice' AND r.state='due' AND ($subject=0 OR p.subject_id=$subject)
            ORDER BY r.due_at,r.id LIMIT 100;
            """, ("$subject", subject));
        using var rows = cmd.ExecuteReader();
        var list = new List<StudyRetest>();
        while (rows.Read())
            list.Add(Retest(rows));
        return [.. list];
    }

    private static StudyRetest? ReadPendingRetest(SqliteConnection c, SqliteTransaction tx, long mistake)
    {
        using var cmd = Command(c, tx, """
            SELECT id,due_at,state,fresh_reference FROM retest WHERE mistake_id=$mistake AND state='due';
            """, ("$mistake", mistake));
        using var row = cmd.ExecuteReader();
        return row.Read() ? Retest(row) : null;
    }

    private static StudyRetest Retest(SqliteDataReader row) =>
        new(Id(row, 0), row.GetString(1), row.GetString(2), row.GetString(3));

    private static (long Subject, long? Concept) ReadRetestSource(SqliteConnection c, SqliteTransaction tx, long mistake)
    {
        using var cmd = Command(c, tx, """
            SELECT p.subject_id,m.concept_id FROM mistake m JOIN attempt a ON a.id=m.attempt_id
            JOIN session s ON s.id=a.session_id JOIN paper p ON p.id=s.paper_id
            JOIN enrollment e ON e.subject_id=p.subject_id AND e.student_id=1 AND e.is_active=1
            WHERE m.id=$mistake AND s.student_id=1 AND p.purpose='practice';
            """, ("$mistake", mistake));
        using var row = cmd.ExecuteReader();
        Require(row.Read(), "NOT_FOUND", "Practice mistake was not found.");
        return (row.GetInt64(0), row.IsDBNull(1) ? null : row.GetInt64(1));
    }

    private static StudyAttempt? FindAttempt(SqliteConnection c, SqliteTransaction tx, string filter,
        params (string Name, object Value)[] parameters)
    {
        const string select = """
            SELECT a.id,a.assistance,a.outcome,a.hint_count,a.earned_hundredths,a.possible_hundredths,
                   a.rubric_source,a.feedback,a.submitted_at,a.elapsed_ms FROM attempt a
            """;
        using var cmd = Command(c, tx, select + "\n" + filter, parameters);
        using var row = cmd.ExecuteReader();
        return row.Read() ? new(Id(row, 0), row.GetString(1), row.GetString(2), row.GetInt32(3),
            Number(row, 4) / 100m, Number(row, 5) / 100m, Text(row, 6), Text(row, 7), row.GetString(8), Number(row, 9)) : null;
    }

    private static long? ValidateConcept(SqliteConnection c, SqliteTransaction tx, string? value, long subject)
    {
        if (value is null)
            return null;
        long id = ParseId(value, "conceptId");
        Require(OptionalScalar(c, tx, """
            SELECT 1 FROM concept co JOIN chapter ch ON ch.id=co.chapter_id WHERE co.id=$id AND ch.subject_id=$subject;
            """, ("$id", id), ("$subject", subject)) is not null, "NOT_FOUND", "Concept is outside this subject.");
        return id;
    }

    private static int? Marks(decimal? marks)
    {
        if (marks is null)
            return null;
        Require(marks is >= 0 and <= 1000 && decimal.Round(marks.Value, 2) == marks.Value,
            "INVALID_INPUT", "Marks must have at most two decimal places.");
        return (int)(marks.Value * 100);
    }
}
