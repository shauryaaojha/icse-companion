using System.Globalization;
using Companion.Contracts.Study;
using Microsoft.Data.Sqlite;

namespace Companion.Infrastructure.Sqlite;

public sealed partial class StudyDatabase
{
    private StudyReply Start(StartSessionInput input) =>
        Write(StudyOperations.StartSession, input.RequestId, input, (c, tx) =>
        {
            EnsurePracticeAllowed(c, tx);
            long paper = ParseId(input.PaperId, "paperId");
            Require(OptionalScalar(c, tx, """
                SELECT 1 FROM paper p JOIN enrollment e ON e.subject_id=p.subject_id
                WHERE p.id=$paper AND p.purpose='practice' AND e.student_id=1 AND e.is_active=1;
                """, ("$paper", paper)) is not null, "NOT_FOUND", "Registered practice paper was not found.");

            StudySession? selected = input.SessionId is null
                ? FindSession(c, tx, """
                    WHERE s.paper_id=$paper AND s.student_id=1 AND s.state<>'finished'
                    ORDER BY (s.state='paused'),s.updated_at DESC,s.id DESC LIMIT 1
                    """, ("$paper", paper))
                : LookupSession(c, tx, ParseId(input.SessionId, "sessionId"));

            if (input.SessionId is not null)
                Require(selected?.SessionVersion == input.ExpectedSessionVersion, "STALE_STATE", "Refresh the session before resuming.");

            if (selected is not null)
                Require(selected.PaperId == input.PaperId && selected.State != "finished", "INVALID_INPUT",
                    "Choose an unfinished session on this paper.");

            long? selectedId = selected is null ? null : ParseId(selected.Id, "sessionId");
            if (selected?.State == "active")
                return selected;

            DateTimeOffset now = DateTimeOffset.UtcNow;
            StudySession? other = FindSession(c, tx, """
                WHERE s.student_id=1 AND s.state IN ('active','on_break') AND s.id<>$selected LIMIT 1
                """, ("$selected", selectedId ?? 0));
            if (other is not null)
                ChangeState(c, tx, ParseId(other.Id, "sessionId"), "paused", now);

            if (selectedId is null)
            {
                selectedId = (long)RunScalar(c, tx, """
                    INSERT INTO session(student_id,paper_id,state,updated_at)
                    VALUES(1,$paper,'active',$now) RETURNING id;
                    """, ("$paper", paper), ("$now", now.ToString("O")));
                OpenInterval(c, tx, selectedId.Value, "active", now);
            }
            else
            {
                ChangeState(c, tx, selectedId.Value, "active", now);
            }

            return LookupSession(c, tx, selectedId.Value);
        });

    private StudyReply SetState(SetSessionStateInput input) =>
        Write(StudyOperations.SetSessionState, input.RequestId, input, (c, tx) =>
        {
            long sessionId = ParseId(input.SessionId, "sessionId");
            StudySession session = LookupSession(c, tx, sessionId);
            Require(session.SessionVersion == input.ExpectedSessionVersion, "STALE_STATE", "Refresh the session before changing state.");
            bool allowed = (session.State, input.TargetState) switch
            {
                ("active", "on_break" or "paused" or "finished") => true,
                ("on_break", "active" or "paused" or "finished") => true,
                ("paused", "active" or "finished") => true,
                _ => false
            };
            Require(allowed, "INVALID_INPUT", "Invalid study session transition.");
            if (input.TargetState == "active")
            {
                EnsurePracticeAllowed(c, tx);
                Require(OptionalScalar(c, tx, """
                    SELECT 1 FROM session WHERE student_id=1 AND id<>$id AND state IN ('active','on_break');
                    """, ("$id", sessionId)) is null, "STALE_STATE", "Another session is open. Select this paper to switch.");
            }

            ChangeState(c, tx, sessionId, input.TargetState, DateTimeOffset.UtcNow);
            return LookupSession(c, tx, sessionId);
        });

    private StudyReply SaveProgress(UpdateProgressInput input) =>
        Write(StudyOperations.UpdateProgress, input.RequestId, input, (c, tx) =>
        {
            long sessionId = ParseId(input.SessionId, "sessionId");
            long questionId = ParseId(input.QuestionId, "questionId");
            StudySession session = LookupSession(c, tx, sessionId);
            Require(session.SessionVersion == input.ExpectedSessionVersion && session.State == "active", "STALE_STATE",
                "The session is inactive or changed. Read the current context.");
            Require(input.Stage is "queued" or "attempting" or "guided" or "completed" or "needs_review", "INVALID_INPUT",
                "Invalid question progress stage.");
            long paper = ParseId(session.PaperId, "paperId");
            Require(OptionalScalar(c, tx, """
                SELECT 1 FROM question WHERE id=$question AND paper_id=$paper;
                """, ("$question", questionId), ("$paper", paper)) is not null, "NOT_FOUND", "Question is not on this paper.");

            long? version = (long?)OptionalScalar(c, tx, """
                SELECT version FROM question_progress WHERE session_id=$session AND question_id=$question;
                """, ("$session", sessionId), ("$question", questionId));
            Require(version == input.ExpectedProgressVersion, "STALE_STATE", "Refresh the question before updating its progress.");
            long nextVersion = (version ?? 0) + 1;
            string? feedback = Clean(input.Feedback, 1000, "feedback");
            string? correction = Clean(input.Correction, 1000, "correction");
            Run(c, tx, """
                INSERT INTO question_progress(paper_id,session_id,question_id,stage,version,feedback,correction)
                VALUES($paper,$session,$question,$stage,$version,$feedback,$correction)
                ON CONFLICT(session_id,question_id) DO UPDATE SET stage=excluded.stage,version=excluded.version,
                    feedback=COALESCE(excluded.feedback,question_progress.feedback),
                    correction=COALESCE(excluded.correction,question_progress.correction);
                """, ("$paper", paper), ("$session", sessionId), ("$question", questionId), ("$stage", input.Stage),
                ("$version", nextVersion), ("$feedback", Db(feedback)), ("$correction", Db(correction)));
            Run(c, tx, """
                UPDATE session SET checkpoint_question_id=$question,version=version+1,updated_at=$now WHERE id=$session;
                """, ("$question", questionId), ("$now", DateTimeOffset.UtcNow.ToString("O")), ("$session", sessionId));
            return new SavedProgress(input.QuestionId, session.SessionVersion + 1, checked((int)nextVersion));
        });

    private static void EnsurePracticeAllowed(SqliteConnection c, SqliteTransaction tx)
    {
        ExpireMock(c, tx, DateTimeOffset.UtcNow);
        Require(!HasOpenMock(c, tx), "FORBIDDEN", "Finish the timed mock before starting a practice session.");
    }

    private static void ChangeState(SqliteConnection c, SqliteTransaction tx, long id, string state, DateTimeOffset now)
    {
        if (OptionalScalar(c, tx, """
            SELECT started_at FROM session_interval WHERE session_id=$id AND ended_at IS NULL;
            """, ("$id", id)) is string open)
        {
            DateTimeOffset start = DateTimeOffset.Parse(open, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
            DateTimeOffset end = now < start ? start : now;
            Run(c, tx, """
                UPDATE session_interval SET ended_at=$end,elapsed_ms=$elapsed WHERE session_id=$id AND ended_at IS NULL;
                """, ("$end", end.ToString("O")), ("$elapsed", (long)(end - start).TotalMilliseconds), ("$id", id));
        }

        Run(c, tx, "UPDATE session SET state=$state,version=version+1,updated_at=$now WHERE id=$id;",
            ("$state", state), ("$now", now.ToString("O")), ("$id", id));
        if (state is "active" or "on_break")
            OpenInterval(c, tx, id, state == "active" ? "active" : "break", now);
    }

    private static void OpenInterval(SqliteConnection c, SqliteTransaction tx, long id, string kind, DateTimeOffset now) =>
        Run(c, tx, "INSERT INTO session_interval(session_id,kind,started_at,last_observed_at) VALUES($id,$kind,$now,$now);",
            ("$id", id), ("$kind", kind), ("$now", now.ToString("O")));
}
