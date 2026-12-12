using System.Security.Cryptography;
using Companion.Contracts.Local;
using Companion.Contracts.Study;
using Microsoft.Data.Sqlite;

namespace Companion.Infrastructure.Sqlite;

public sealed partial class StudyDatabase
{
    private const int GuardianIterations = 210_000;

    private StudyReply ConfigureGuardian(GuardianSetup input)
    {
        Require(input.Passphrase is { Length: >= 8 and <= 100 } && !string.IsNullOrWhiteSpace(input.Passphrase),
            "INVALID_INPUT", "Use a guardian passphrase of 8 to 100 characters.");
        using var c = Open();
        using var tx = c.BeginTransaction();
        if (OptionalScalar(c, tx, "SELECT 1 FROM guardian_credential WHERE id=1;") is not null)
        {
            VerifyGuardian(c, tx, input.Passphrase);
            return Success(Revision(c, tx), new ReviewId("1"));
        }

        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] verifier = GuardianKey(input.Passphrase, salt);
        Run(c, tx, "INSERT INTO guardian_credential VALUES(1,$salt,$verifier);", ("$salt", salt), ("$verifier", verifier));
        Run(c, tx, "UPDATE app_revision SET revision=revision+1 WHERE id=1;");
        long revision = Revision(c, tx);
        tx.Commit();
        return Success(revision, new ReviewId("1"));
    }

    private StudyReply ReserveMock(MockReservation input)
    {
        VerifyGuardian(input.GuardianCode);
        return Write(MockOperations.Reserve, input.RequestId, input with { GuardianCode = "" }, (c, tx) =>
        {
            long subject = ActiveSubject(c, tx, input.SubjectId);
            string label = RequiredText(input.Label, 140, "printed paper reference");
            Require(input.ReadingMinutes is >= 0 and <= 60 && input.WritingMinutes is >= 1 and <= 300,
                "INVALID_INPUT", "Reading time must be 0–60 minutes and writing time 1–300 minutes.");
            Require(OptionalScalar(c, tx, """
                SELECT 1 FROM paper WHERE subject_id=$subject AND set_label=$label COLLATE NOCASE AND purpose='practice';
                """, ("$subject", subject), ("$label", label)) is null, "INVALID_INPUT",
                "That label is already used by a practice paper. Choose an unseen paper.");
            var existing = OptionalScalar(c, tx, """
                SELECT id FROM mock_reservation WHERE subject_id=$subject AND label=$label COLLATE NOCASE;
                """, ("$subject", subject), ("$label", label));
            Require(existing is null, "INVALID_INPUT", "That mock paper has already been reserved.");
            long id = (long)RunScalar(c, tx, """
                INSERT INTO mock_reservation(subject_id,label,reading_minutes,writing_minutes)
                VALUES($subject,$label,$reading,$writing) RETURNING id;
                """, ("$subject", subject), ("$label", label), ("$reading", input.ReadingMinutes), ("$writing", input.WritingMinutes));
            return new ReviewId(Id(id));
        });
    }

    private StudyReply StartMock(MockStart input) => Write(MockOperations.Start, input.RequestId, input, (c, tx) =>
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;
        ExpireMock(c, tx, now);
        Require(!HasOpenMock(c, tx), "STALE_STATE", "A mock is already running.");
        long reservation = ParseId(input.ReservationId, "reservationId");
        var papers = AvailableMockPapers(c, tx, reservation);
        Require(papers.Length == 1, "NOT_FOUND", "An unused reserved mock paper was not found.");
        MockPaper paper = papers[0];

        var study = FindSession(c, tx, "WHERE s.student_id=1 AND s.state IN ('active','on_break') LIMIT 1;");
        if (study is not null)
            ChangeState(c, tx, ParseId(study.Id, "sessionId"), "paused", now);

        string read = now.AddMinutes(paper.ReadingMinutes).ToString("O");
        string write = now.AddMinutes(paper.ReadingMinutes + paper.WritingMinutes).ToString("O");
        long id = (long)RunScalar(c, tx, """
            INSERT INTO mock_run(student_id,reservation_id,started_at,reading_deadline,writing_deadline)
            VALUES(1,$paper,$now,$read,$write) RETURNING id;
            """, ("$paper", reservation), ("$now", now.ToString("O")), ("$read", read), ("$write", write));
        return new MockRun(Id(id), paper.Label, paper.Subject, read, write, null, null);
    });

    private StudyReply SubmitMock(MockSubmit input) => Write(MockOperations.Submit, input.RequestId, input, (c, tx) =>
    {
        long id = ParseId(input.RunId, "runId");
        DateTimeOffset now = DateTimeOffset.UtcNow;
        ExpireMock(c, tx, now);
        MockRun run = FindMockRun(c, tx, id);
        if (run.SubmittedAt is not null)
            return run;
        string instant = now.ToString("O");
        Require(string.CompareOrdinal(instant, run.ReadingDeadline) >= 0, "STALE_STATE", "Reading time is still active.");
        Run(c, tx, "UPDATE mock_run SET submitted_at=$now WHERE id=$id;", ("$now", instant), ("$id", id));
        return run with { SubmittedAt = instant };
    });

    private StudyReply GradeMock(MockMark input)
    {
        VerifyGuardian(input.GuardianCode);
        return Write(MockOperations.Score, input.RequestId, input with { GuardianCode = "" }, (c, tx) =>
        {
            long id = ParseId(input.RunId, "runId");
            DateTimeOffset now = DateTimeOffset.UtcNow;
            ExpireMock(c, tx, now);
            MockRun run = FindMockRun(c, tx, id);
            Require(run.SubmittedAt is not null, "FORBIDDEN", "Score review is available after submission.");
            int? earned = Marks(input.Earned);
            int? possible = Marks(input.Possible);
            Require(earned is not null && possible > 0 && earned <= possible, "INVALID_INPUT", "Enter valid raw marks and a denominator.");
            string rubric = RequiredText(input.RubricSource, 300, "marking source");
            string coverage = RequiredText(input.Coverage, 500, "coverage or sections attempted");
            Run(c, tx, """
                INSERT INTO mock_score VALUES($id,$earned,$possible,$rubric,$coverage,$at)
                ON CONFLICT(run_id) DO UPDATE SET earned_hundredths=excluded.earned_hundredths,
                   possible_hundredths=excluded.possible_hundredths,rubric_source=excluded.rubric_source,
                   coverage=excluded.coverage,reviewed_at=excluded.reviewed_at;
                """, ("$id", id), ("$earned", earned!.Value), ("$possible", possible!.Value),
                ("$rubric", rubric), ("$coverage", coverage), ("$at", now.ToString("O")));
            return run with { Score = new MockScore(input.Earned, input.Possible, rubric, coverage) };
        });
    }

    private StudyReply ReadMockOverview()
    {
        using var c = Open();
        using var tx = c.BeginTransaction();
        ExpireMock(c, tx, DateTimeOffset.UtcNow);
        long revision = Revision(c, tx);
        bool guardian = OptionalScalar(c, tx, "SELECT 1 FROM guardian_credential WHERE id=1;") is not null;
        MockPaper[] available = AvailableMockPapers(c, tx, 0);
        var active = Rows(c, tx, MockRunSelect + " WHERE r.student_id=1 AND r.submitted_at IS NULL;", ReadMockRun).SingleOrDefault();
        var history = Rows(c, tx, MockRunSelect + """
             WHERE r.student_id=1 AND r.submitted_at IS NOT NULL ORDER BY r.submitted_at DESC,r.id DESC LIMIT 100;
            """, ReadMockRun);
        tx.Commit();
        return Success(revision, new MockOverview(guardian, available, active, history));
    }

    private static MockPaper[] AvailableMockPapers(SqliteConnection c, SqliteTransaction tx, long reservation)
    {
        using var command = Command(c, tx, """
            SELECT m.id,s.display_name,m.label,m.reading_minutes,m.writing_minutes FROM mock_reservation m
            JOIN subject s ON s.id=m.subject_id JOIN enrollment e ON e.subject_id=s.id
            WHERE e.student_id=1 AND e.is_active=1 AND ($id=0 OR m.id=$id) AND NOT EXISTS(
                SELECT 1 FROM mock_run r WHERE r.reservation_id=m.id
            ) ORDER BY s.display_name,m.id LIMIT 100;
            """, ("$id", reservation));
        using var rows = command.ExecuteReader();
        var list = new List<MockPaper>();
        while (rows.Read())
            list.Add(new(Id(rows, 0), rows.GetString(1), rows.GetString(2), rows.GetInt32(3), rows.GetInt32(4)));
        return [.. list];
    }

    private const string MockRunSelect = """
        SELECT r.id,p.label,s.display_name,r.reading_deadline,r.writing_deadline,r.submitted_at,
            m.earned_hundredths,m.possible_hundredths,m.rubric_source,m.coverage
        FROM mock_run r JOIN mock_reservation p ON p.id=r.reservation_id JOIN subject s ON s.id=p.subject_id
        LEFT JOIN mock_score m ON m.run_id=r.id AND r.submitted_at IS NOT NULL
        """;

    private static MockRun FindMockRun(SqliteConnection c, SqliteTransaction tx, long id)
    {
        using var query = Command(c, tx, MockRunSelect + " WHERE r.student_id=1 AND r.id=$id;", ("$id", id));
        using var row = query.ExecuteReader();
        Require(row.Read(), "NOT_FOUND", "Mock run was not found.");
        return ReadMockRun(row);
    }

    private static MockRun ReadMockRun(SqliteDataReader row) => new(Id(row, 0), row.GetString(1), row.GetString(2),
        row.GetString(3), row.GetString(4), Text(row, 5), row.IsDBNull(6) ? null :
        new MockScore(row.GetInt32(6) / 100m, row.GetInt32(7) / 100m, row.GetString(8), row.GetString(9)));

    private static bool HasOpenMock(SqliteConnection c, SqliteTransaction tx) =>
        OptionalScalar(c, tx, "SELECT 1 FROM mock_run WHERE student_id=1 AND submitted_at IS NULL;") is not null;

    private static void ExpireMock(SqliteConnection c, SqliteTransaction tx, DateTimeOffset now)
    {
        using var expire = Command(c, tx, """
            UPDATE mock_run SET submitted_at=writing_deadline
            WHERE student_id=1 AND submitted_at IS NULL AND writing_deadline<=$now;
            """, ("$now", now.ToString("O")));
        if (expire.ExecuteNonQuery() > 0)
            Run(c, tx, "UPDATE app_revision SET revision=revision+1 WHERE id=1;");
    }

    private void VerifyGuardian(string passphrase)
    {
        using var c = Open();
        using var tx = c.BeginTransaction(deferred: true);
        VerifyGuardian(c, tx, passphrase);
    }

    private static void VerifyGuardian(SqliteConnection c, SqliteTransaction tx, string passphrase)
    {
        Require(passphrase is { Length: >= 8 and <= 100 }, "FORBIDDEN", "Enter the guardian passphrase.");
        using var query = Command(c, tx, "SELECT salt,verifier FROM guardian_credential WHERE id=1;");
        using var row = query.ExecuteReader();
        Require(row.Read(), "FORBIDDEN", "Set up guardian authorization before reserving or grading a mock.");
        var salt = (byte[])row.GetValue(0);
        var verifier = (byte[])row.GetValue(1);
        Require(CryptographicOperations.FixedTimeEquals(verifier, GuardianKey(passphrase, salt)),
            "FORBIDDEN", "Guardian passphrase was not accepted.");
    }

    private static byte[] GuardianKey(string passphrase, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(passphrase, salt, GuardianIterations, HashAlgorithmName.SHA256, 32);
}
