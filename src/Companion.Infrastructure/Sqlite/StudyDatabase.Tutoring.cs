using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Companion.Contracts.Diagnostics;
using Companion.Contracts.Local;
using Companion.Contracts.Study;
using Microsoft.Data.Sqlite;

namespace Companion.Infrastructure.Sqlite;

public sealed partial class StudyDatabase
{
    private const string TutorScope = "local_tutor";
    private const string SessionColumns = """
        SELECT s.id,s.paper_id,p.set_label,s.state,s.version,s.checkpoint_question_id,
               COALESCE((SELECT SUM(i.elapsed_ms) FROM session_interval i WHERE i.session_id=s.id AND i.kind='active'),0),
               (SELECT i.started_at FROM session_interval i WHERE i.session_id=s.id AND i.ended_at IS NULL)
        FROM session s JOIN paper p ON p.id=s.paper_id
        """;

    public StudyReply ExecuteStudy(string operation, JsonElement payload)
    {
        try
        {
            if (operation is StudyOperations.Context or StudyOperations.RegisterPaper or StudyOperations.StartSession
                or StudyOperations.UpdateProgress or StudyOperations.SetSessionState or RevisionOperations.ChapterRevision
                or RevisionOperations.RecordAttempt or RevisionOperations.SaveConcept or RevisionOperations.ScheduleRetest
                or ReviewOperations.Overview or ReviewOperations.SaveChapter or ReviewOperations.ResolveNote or ReviewOperations.ConfirmNotebook
                or ReviewOperations.SaveExam or ReviewOperations.MergeConcepts or ReviewOperations.LinkTopic)
            {
                using var c = Open();
                Require(OptionalScalar(c, null, """
                    SELECT 1 FROM mock_run WHERE student_id=1 AND submitted_at IS NULL AND writing_deadline>$now;
                    """, ("$now", DateTimeOffset.UtcNow.ToString("O"))) is null,
                    "FORBIDDEN", "Study and revision tools are locked inside Companion while a timed mock is running.");
            }

            return operation switch
            {
                StudyOperations.Context => ReadStudyContext(Decode<StudyContextInput>(payload)),
                StudyOperations.RegisterPaper => Register(Decode<RegisterPaperInput>(payload)),
                StudyOperations.StartSession => Start(Decode<StartSessionInput>(payload)),
                StudyOperations.UpdateProgress => SaveProgress(Decode<UpdateProgressInput>(payload)),
                StudyOperations.SetSessionState => SetState(Decode<SetSessionStateInput>(payload)),
                RevisionOperations.ChapterRevision => ReadChapterRevision(Decode<ChapterRevisionInput>(payload)),
                RevisionOperations.SaveConcept => SaveConcept(Decode<ConceptInput>(payload)),
                RevisionOperations.RecordAttempt => RecordAttempt(Decode<AttemptInput>(payload)),
                RevisionOperations.ScheduleRetest => ScheduleRetest(Decode<RetestInput>(payload)),
                ReviewOperations.Overview => ReviewDashboard(),
                ReviewOperations.SaveChapter => SaveChapter(Decode<SaveChapterInput>(payload)),
                ReviewOperations.ResolveNote => ResolveNote(Decode<ResolveNoteInput>(payload)),
                ReviewOperations.ConfirmNotebook => ConfirmNotebook(Decode<ConfirmNotebookInput>(payload)),
                ReviewOperations.MergeConcepts => MergeConcepts(Decode<MergeConceptsInput>(payload)),
                ReviewOperations.LinkTopic => LinkTopic(Decode<TopicLinkInput>(payload)),
                ReviewOperations.SaveExam => SaveExam(Decode<SaveExamInput>(payload)),
                LocalBrokerClient.InactivityOperation => PauseForInactivity(),
                MockOperations.Overview => ReadMockOverview(),
                MockOperations.ConfigureGuardian => ConfigureGuardian(Decode<GuardianSetup>(payload)),
                MockOperations.Reserve => ReserveMock(Decode<MockReservation>(payload)),
                MockOperations.Start => StartMock(Decode<MockStart>(payload)),
                MockOperations.Submit => SubmitMock(Decode<MockSubmit>(payload)),
                MockOperations.Backup => BackupStudy(Decode<GuardianBackup>(payload)),
                MockOperations.Score => GradeMock(Decode<MockMark>(payload)),
                _ => throw new StudyException("INVALID_INPUT", "Unknown study operation.")
            };
        }
        catch (StudyException exception)
        {
            return new(0, null, new(exception.Code, exception.Message));
        }
        catch (JsonException)
        {
            return new(0, null, new("INVALID_INPUT", "Invalid study payload."));
        }
    }

    private static T Decode<T>(JsonElement payload) =>
        payload.Deserialize<T>(FixtureProtocol.Json) ?? throw new JsonException();

    private StudyReply ReadStudyContext(StudyContextInput input)
    {
        using var connection = Open();
        using var tx = connection.BeginTransaction(deferred: true);
        var subjects = new List<StudySubject>();
        using (var query = Command(connection, tx, """
            SELECT s.id,s.display_name FROM enrollment e JOIN subject s ON s.id=e.subject_id
            WHERE e.student_id=1 AND e.is_active=1 ORDER BY s.display_name,s.id
            """))
        using (var rows = query.ExecuteReader())
        {
            while (rows.Read())
                subjects.Add(new(Id(rows, 0), rows.GetString(1)));
        }

        long subject = input.SubjectId is null ? 0 : ParseId(input.SubjectId, "subjectId");
        if (subject > 0)
            Require(subjects.Any(item => item.Id == input.SubjectId), "NOT_FOUND", "Subject is not actively registered.");
        StudySession? session = FindSession(connection, tx, """
            WHERE s.student_id=1 AND p.purpose='practice' AND s.state<>'finished'
              AND ($subject=0 OR p.subject_id=$subject)
              AND EXISTS (SELECT 1 FROM enrollment WHERE student_id=1 AND subject_id=p.subject_id AND is_active=1)
            ORDER BY (s.state='paused'),s.updated_at DESC,s.id DESC LIMIT 1
            """, ("$subject", subject));
        var questions = new List<StudyQuestion>();
        var papers = new List<StudyPaper>();
        using (var query = Command(connection, tx, """
            SELECT p.id,p.subject_id,p.set_label,p.indexing_status
            FROM paper p JOIN enrollment e ON e.subject_id=p.subject_id AND e.student_id=1
            WHERE p.purpose='practice' AND e.is_active=1 AND ($subject=0 OR p.subject_id=$subject)
            ORDER BY p.id DESC LIMIT 100;
            """, ("$subject", subject)))
        using (var rows = query.ExecuteReader())
        {
            while (rows.Read())
                papers.Add(new(Id(rows, 0), Id(rows, 1), rows.GetString(2), rows.GetString(3)));
        }

        if (session is not null)
        {
            long after = input.AfterQuestionId is null ? 0 : ParseId(input.AfterQuestionId, "afterQuestionId");
            using var query = Command(connection, tx, """
                SELECT q.id,q.question_key,q.source_locator,q.marks_possible,q.compulsory,
                       qp.stage,qp.version,qp.feedback,qp.correction
                FROM question q
                LEFT JOIN question_progress qp ON qp.question_id=q.id AND qp.session_id=$session
                WHERE q.paper_id=$paper AND q.id>$after ORDER BY q.id LIMIT 101
                """, ("$paper", ParseId(session.PaperId, "paperId")), ("$session", ParseId(session.Id, "sessionId")), ("$after", after));
            using var rows = query.ExecuteReader();
            while (rows.Read())
            {
                questions.Add(new(Id(rows, 0), rows.GetString(1), Text(rows, 2), Number(rows, 3), rows.GetBoolean(4),
                    Text(rows, 5), Number(rows, 6), Text(rows, 7), Text(rows, 8)));
            }
        }

        string? cursor = null;
        if (questions.Count > 100)
        {
            questions.RemoveAt(100);
            cursor = questions[^1].Id;
        }

        ChapterRevision? chapter = input.ChapterId is null ? null : LoadChapter(connection, tx, new(input.ChapterId, null), subject);
        return Success(Revision(connection, tx), new StudyContext([.. subjects], session, [.. questions], cursor, [.. papers],
            ListChapters(connection, tx, subject), DueRetests(connection, tx, subject), chapter));
    }

    private StudyReply Write<T>(string operation, Guid requestId, T input,
        Func<SqliteConnection, SqliteTransaction, object> execute)
    {
        Require(requestId != Guid.Empty, "INVALID_INPUT", "A non-empty requestId is required.");
        string hash = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(input, FixtureProtocol.Json)));
        string requestKey = requestId.ToString("N");

        using var connection = Open();
        using var tx = connection.BeginTransaction();
        using (var query = Command(connection, tx, """
            SELECT operation,payload_hash,result_json,committed_revision FROM request_receipt
            WHERE actor_scope=$scope AND request_id=$request
            """, ("$scope", TutorScope), ("$request", requestKey)))
        using (var row = query.ExecuteReader())
        {
            if (row.Read())
            {
                Require(row.GetString(0) == operation && row.GetString(1) == hash, "REQUEST_CONFLICT",
                    "This requestId was used with different inputs.");
                return new(row.GetInt64(3), JsonSerializer.Deserialize<JsonElement>(row.GetString(2)), null);
            }
        }

        object data = execute(connection, tx);
        Run(connection, tx, "UPDATE app_revision SET revision=revision+1 WHERE id=1;");
        long revision = Revision(connection, tx);
        var response = Success(revision, data);
        Run(connection, tx, "INSERT INTO request_receipt VALUES ($scope,$request,$operation,$hash,$result,$revision);",
            ("$scope", TutorScope), ("$request", requestKey), ("$operation", operation), ("$hash", hash),
            ("$result", response.Data!.Value.GetRawText()), ("$revision", revision));
        tx.Commit();
        return response;
    }

    private static StudyReply Success(long revision, object data) =>
        new(revision, JsonSerializer.SerializeToElement(data, FixtureProtocol.Json), null);

    private static long Revision(SqliteConnection connection, SqliteTransaction tx) =>
        (long)RunScalar(connection, tx, "SELECT revision FROM app_revision WHERE id=1;");

    private static object? OptionalScalar(SqliteConnection c, SqliteTransaction? tx, string sql,
        params (string Name, object Value)[] parameters)
    {
        using var cmd = Command(c, tx, sql, parameters);
        return cmd.ExecuteScalar();
    }

    private static StudySession? FindSession(SqliteConnection c, SqliteTransaction tx, string filter,
        params (string Name, object Value)[] parameters)
    {
        using var cmd = Command(c, tx, SessionColumns + "\n" + filter, parameters);
        using var row = cmd.ExecuteReader();
        return row.Read() ? new(Id(row, 0), Id(row, 1), row.GetString(2), row.GetString(3), row.GetInt32(4),
            row.IsDBNull(5) ? null : Id(row, 5), row.GetInt64(6), Text(row, 7)) : null;
    }

    private static StudySession LookupSession(SqliteConnection c, SqliteTransaction tx, long id) =>
        FindSession(c, tx, """
            WHERE s.id=$id AND s.student_id=1 AND p.purpose='practice'
              AND EXISTS (SELECT 1 FROM enrollment WHERE student_id=1 AND subject_id=p.subject_id AND is_active=1)
            """, ("$id", id)) ?? throw new StudyException("NOT_FOUND", "Study session was not found.");

    private static string Id(SqliteDataReader row, int index) => row.GetInt64(index).ToString(CultureInfo.InvariantCulture);
    private static string? Text(SqliteDataReader row, int index) => row.IsDBNull(index) ? null : row.GetString(index);
    private static int? Number(SqliteDataReader row, int index) => row.IsDBNull(index) ? null : row.GetInt32(index);

    private static long ParseId(string? value, string field)
    {
        Require(long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long id) && id > 0
            && id.ToString(CultureInfo.InvariantCulture) == value, "INVALID_INPUT", $"Invalid {field}.");
        return id;
    }

    private static string? Clean(string? value, int max, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        Require(value.Length <= max && !value.Contains('\0'), "INVALID_INPUT", $"Invalid {field}.");
        return value.Trim();
    }

    private static object Db(object? value) => value ?? DBNull.Value;

    private static void Require(bool condition, string code, string message)
    {
        if (!condition)
            throw new StudyException(code, message);
    }

    private sealed class StudyException(string code, string message) : Exception(message)
    {
        public string Code { get; } = code;
    }
}
