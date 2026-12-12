using Companion.Application.Registration;
using Companion.Contracts.Study;
using Microsoft.Data.Sqlite;

namespace Companion.Infrastructure.Sqlite;

public sealed record StudyReadModel(long Revision, string[] Subjects, int PaperCount, int QuestionCount,
    int FinishedQuestions, string? ActivePaper, string? SessionState, string? Checkpoint, StudySession? Session);

public sealed partial class StudyDatabase
{
    private const int CurrentVersion = 4;
    private static readonly string[] Migrations = ["001-foundation.sql", "002-study.sql", "003-tutoring.sql", "004-revision.sql"];
    private readonly string connectionString;
    private readonly string databasePath;

    public StudyDatabase(string profileRoot)
    {
        databasePath = Path.Combine(profileRoot, "companion.db");
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true,
            DefaultTimeout = 3,
            Pooling = false
        }.ToString();
    }

    public void Initialize()
    {
        bool existed = File.Exists(databasePath);
        using var connection = Open();
        long version = (long)RunScalar(connection, null, "PRAGMA user_version;");
        if (version > CurrentVersion)
            throw new InvalidOperationException("The database requires a newer Companion.");
        if (version == CurrentVersion)
            return;

        if (existed)
        {
            string backupPath = Path.Combine(Path.GetDirectoryName(databasePath)!,
                $"companion-before-v{CurrentVersion}-{Guid.NewGuid():N}.db");
            using var backup = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = backupPath,
                Pooling = false
            }.ToString());
            backup.Open();
            connection.BackupDatabase(backup);
            if ((string)RunScalar(backup, null, "PRAGMA quick_check;") != "ok")
                throw new InvalidOperationException("The database backup failed validation.");
        }

        using var transaction = connection.BeginTransaction();
        for (int index = checked((int)version); index < Migrations.Length; index++)
        {
            string resource = $"Companion.Infrastructure.Sqlite.Migrations.{Migrations[index]}";
            using Stream migration = typeof(StudyDatabase).Assembly.GetManifestResourceStream(resource)
                ?? throw new InvalidOperationException($"Missing migration {Migrations[index]}.");
            using var reader = new StreamReader(migration);
            Run(connection, transaction, reader.ReadToEnd());
        }

        using var check = Command(connection, transaction, "PRAGMA foreign_key_check;");
        using (var violations = check.ExecuteReader())
        {
            if (violations.Read())
                throw new InvalidOperationException("Database migration failed foreign key validation.");
        }

        Run(connection, transaction, $"PRAGMA user_version = {CurrentVersion};");
        transaction.Commit();
    }

    public void ImportRegistration(Guid draftId, long sequence, string subjects, string language, string electives)
    {
        if (draftId == Guid.Empty || sequence < 0)
            throw new ArgumentException("Invalid registration revision.");

        IReadOnlyList<RegisteredSubject> registration = RegistrationSubjects.Parse(subjects, language, electives);
        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        long latest = (long)RunScalar(connection, transaction, "SELECT COALESCE(MAX(sequence), -1) FROM registration_import;");
        if (sequence <= latest)
        {
            // Completed drafts loaded by older windows can arrive after a newer saved draft.
            return;
        }

        Run(connection, transaction, "DELETE FROM registration_choice WHERE student_id = 1;");
        Run(connection, transaction, "UPDATE enrollment SET is_active = 0 WHERE student_id = 1;");
        foreach (RegisteredSubject subject in registration)
        {
            var name = ("$name", (object)subject.Name);
            var key = ("$key", (object)subject.Key);
            long id = (long)RunScalar(connection, transaction, """
                INSERT INTO subject (normalized_name, display_name) VALUES ($key, $name)
                ON CONFLICT (normalized_name) DO UPDATE SET display_name = excluded.display_name
                RETURNING id;
                """, key, name);
            var subjectId = ("$id", (object)id);
            Run(connection, transaction, """
                INSERT INTO enrollment VALUES (1, $id, 1)
                ON CONFLICT (student_id, subject_id) DO UPDATE SET is_active = 1;
                """, subjectId);
            if (subject.SecondLanguage)
                Run(connection, transaction, "INSERT INTO registration_choice VALUES (1, $id, 'second_language');", subjectId);
            if (subject.Elective)
                Run(connection, transaction, "INSERT INTO registration_choice VALUES (1, $id, 'elective');", subjectId);
        }

        Run(connection, transaction, "INSERT INTO registration_import VALUES ($id, $sequence);",
            ("$id", draftId.ToString("N")), ("$sequence", sequence));
        Run(connection, transaction, "UPDATE app_revision SET revision = revision + 1 WHERE id = 1;");
        transaction.Commit();
    }

    public StudyReadModel ReadSnapshot()
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction(deferred: true);
        long revision = (long)RunScalar(connection, transaction, "SELECT revision FROM app_revision WHERE id = 1;");
        var subjects = new List<string>();
        using (var query = Command(connection, transaction, """
            SELECT subject.display_name
            FROM enrollment JOIN subject ON subject.id = enrollment.subject_id
            WHERE enrollment.student_id = 1 AND enrollment.is_active = 1
            ORDER BY subject.display_name COLLATE NOCASE, subject.id;
            """))
        using (var rows = query.ExecuteReader())
        {
            while (rows.Read())
                subjects.Add(rows.GetString(0));
        }

        int papers = Count(connection, transaction, "SELECT COUNT(*) FROM paper WHERE purpose = 'practice';");
        int questions = Count(connection, transaction, """
            SELECT COUNT(*) FROM question JOIN paper ON paper.id = question.paper_id WHERE paper.purpose = 'practice';
            """);
        int finished = Count(connection, transaction, """
            SELECT COUNT(DISTINCT progress.question_id)
            FROM question_progress AS progress
            JOIN paper ON paper.id = progress.paper_id
            WHERE paper.purpose = 'practice' AND progress.stage = 'completed';
            """);

        using var session = Command(connection, transaction, """
            SELECT paper.set_label, session.state, question.question_key, session.id, session.paper_id,
                   session.version, session.checkpoint_question_id,
                   COALESCE((SELECT SUM(i.elapsed_ms) FROM session_interval i WHERE i.session_id=session.id AND i.kind='active'),0),
                   (SELECT i.started_at FROM session_interval i WHERE i.session_id=session.id AND i.ended_at IS NULL)
            FROM session
            JOIN paper ON paper.id = session.paper_id
            LEFT JOIN question ON question.id = session.checkpoint_question_id
            WHERE session.student_id = 1 AND session.state <> 'finished' AND paper.purpose = 'practice'
                  AND EXISTS (SELECT 1 FROM enrollment WHERE student_id=1 AND subject_id=paper.subject_id AND is_active=1)
            ORDER BY CASE session.state WHEN 'active' THEN 0 WHEN 'on_break' THEN 0 ELSE 1 END,
                     session.updated_at DESC, session.id DESC
            LIMIT 1;
            """);
        using var row = session.ExecuteReader();
        return row.Read()
            ? new(revision, [.. subjects], papers, questions, finished,
                row.GetString(0), row.GetString(1), Text(row, 2),
                new StudySession(Id(row, 3), Id(row, 4), row.GetString(0), row.GetString(1), row.GetInt32(5),
                    row.IsDBNull(6) ? null : Id(row, 6), row.GetInt64(7), Text(row, 8)))
            : new(revision, [.. subjects], papers, questions, finished, null, null, null, null);
    }

    private SqliteConnection Open()
    {
        var connection = new SqliteConnection(connectionString);
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    private static int Count(SqliteConnection connection, SqliteTransaction transaction, string sql) =>
        checked((int)(long)RunScalar(connection, transaction, sql));

    private static object RunScalar(SqliteConnection connection, SqliteTransaction? transaction, string sql,
        params (string Name, object Value)[] parameters)
    {
        using var command = Command(connection, transaction, sql, parameters);
        return command.ExecuteScalar() ?? throw new InvalidOperationException("Expected a database result.");
    }

    private static void Run(SqliteConnection connection, SqliteTransaction transaction, string sql,
        params (string Name, object Value)[] parameters)
    {
        using var command = Command(connection, transaction, sql, parameters);
        command.ExecuteNonQuery();
    }

    private static SqliteCommand Command(SqliteConnection connection, SqliteTransaction? transaction, string sql,
        params (string Name, object Value)[] parameters)
    {
        SqliteCommand command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value);
        return command;
    }
}
