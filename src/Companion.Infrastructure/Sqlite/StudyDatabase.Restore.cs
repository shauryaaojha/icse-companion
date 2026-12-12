using System.Text.Json;
using Microsoft.Data.Sqlite;

namespace Companion.Infrastructure.Sqlite;

public sealed partial class StudyDatabase
{
    private const long CompanionApplicationId = 1229148997;
    private const string RestoreMarker = "restore.pending";

    public static void RestoreBackup(string profile, string backupPath, string passphrase)
    {
        var live = new StudyDatabase(profile);
        string original = live.databasePath;
        string backup = Path.GetFullPath(backupPath);
        if (!Path.IsPathFullyQualified(backupPath) || !File.Exists(backup) ||
            string.Equals(original, backup, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException("Choose a Companion backup file outside the live database path.");
        }

        if (File.Exists(original))
            live.FinishPendingRestore();

        using var source = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = backup,
            Mode = SqliteOpenMode.ReadOnly,
            ForeignKeys = true,
            Pooling = false
        }.ToString());
        source.Open();
        ValidateBackup(source, passphrase);
        live.EnsureNoLiveSidecars();

        string token = Guid.NewGuid().ToString("N");
        string stagingDirectory = Path.Combine(profile, ".restore-" + token);
        string priorDirectory = Path.Combine(profile, "Backups");
        Directory.CreateDirectory(stagingDirectory);
        Directory.CreateDirectory(priorDirectory);
        var stage = new StudyDatabase(stagingDirectory);
        string pending = Path.Combine(profile, RestoreMarker);
        string oldDatabase = Path.Combine(priorDirectory, "before-restore-" + token + ".db");
        string oldDraft = Path.Combine(priorDirectory, "before-restore-" + token + ".onboarding.json");

        try
        {
            SaveDatabaseCopy(source, stage.databasePath);
            stage.Initialize(backupExisting: false);

            using (var staged = stage.Open())
            using (var tx = staged.BeginTransaction())
            {
                Run(staged, tx, "INSERT OR REPLACE INTO restore_generation VALUES(1,$token);", ("$token", token));
                tx.Commit();
            }

            string draft = Path.Combine(profile, "onboarding.json");
            if (File.Exists(draft))
                File.Copy(draft, oldDraft);

            WriteProfileFile(pending, token);
            if (File.Exists(original))
                File.Replace(stage.databasePath, original, oldDatabase);
            else
                File.Move(stage.databasePath, original);

            live.FinishPendingRestore();
        }
        finally
        {
            File.Delete(stage.databasePath);
            Directory.Delete(stagingDirectory);
        }
    }

    public void FinishPendingRestore()
    {
        string profile = Path.GetDirectoryName(databasePath)!;
        string pending = Path.Combine(profile, RestoreMarker);
        if (!File.Exists(pending))
            return;

        string token = File.ReadAllText(pending);
        using var live = Open();
        if (OptionalScalar(live, null, "SELECT 1 FROM sqlite_schema WHERE type='table' AND name='restore_generation';") is null ||
            !string.Equals((string?)OptionalScalar(live, null, "SELECT token FROM restore_generation WHERE id=1;"), token, StringComparison.Ordinal))
        {
            // The previous process stopped before replacing the database.
            File.Delete(pending);
            return;
        }

        string draft = Path.Combine(profile, "onboarding.json");
        string? latest = (string?)OptionalScalar(live, null, "SELECT draft_id FROM registration_import ORDER BY sequence DESC LIMIT 1;");
        var names = Strings(live, null, """
            SELECT s.display_name FROM enrollment e JOIN subject s ON s.id=e.subject_id
            WHERE e.student_id=1 AND e.is_active=1 AND NOT EXISTS (
                SELECT 1 FROM registration_choice rc WHERE rc.student_id=1 AND rc.subject_id=s.id
            ) ORDER BY s.display_name;
            """);
        string? language = (string?)OptionalScalar(live, null, """
            SELECT s.display_name FROM registration_choice rc JOIN subject s ON s.id=rc.subject_id
            WHERE rc.student_id=1 AND rc.kind='second_language';
            """);
        var electives = Strings(live, null, """
            SELECT s.display_name FROM registration_choice rc JOIN subject s ON s.id=rc.subject_id
            WHERE rc.student_id=1 AND rc.kind='elective' ORDER BY s.display_name;
            """);
        if (latest is not null && Guid.TryParseExact(latest, "N", out Guid revision))
        {
            long sequence = (long)RunScalar(live, null, "SELECT MAX(sequence) FROM registration_import;");
            if (names.Length == 0)
                names = language is null ? electives : [.. electives, language];
            var recoveredDraft = new
            {
                SchemaVersion = 1,
                Revision = revision,
                Step = 2,
                Subjects = string.Join(", ", names),
                Language = language ?? "",
                Electives = string.Join(", ", electives),
                NotebooksReady = true,
                IsComplete = true,
                Sequence = sequence
            };
            WriteProfileFile(draft, JsonSerializer.Serialize(recoveredDraft));
        }
        else
        {
            // An empty backup has no registered subjects. Its previous draft is held with the retained profile.
            File.Delete(draft);
        }

        File.Delete(pending);
    }

    private void EnsureNoLiveSidecars()
    {
        if (!File.Exists(databasePath))
            return;

        string[] sidecars = ["-journal", "-wal", "-shm"];
        if (!sidecars.Any(suffix => File.Exists(databasePath + suffix)))
            return;

        using (var database = Open())
            RunScalar(database, null, "PRAGMA schema_version;");

        if (sidecars.Any(suffix => File.Exists(databasePath + suffix)))
            throw new IOException("The live database still has a journal or WAL. Reopen the old profile to recover it before restoring.");
    }

    private static void ValidateBackup(SqliteConnection backup, string passphrase)
    {
        long version = (long)RunScalar(backup, null, "PRAGMA user_version;");
        long id = (long)RunScalar(backup, null, "PRAGMA application_id;");
        if (version is < 5 or > CurrentVersion || (version >= 8 && id != CompanionApplicationId) ||
            (string)RunScalar(backup, null, "PRAGMA quick_check;") != "ok" ||
            OptionalScalar(backup, null, "PRAGMA foreign_key_check;") is not null ||
            (long)RunScalar(backup, null, """
                SELECT COUNT(*) FROM sqlite_schema WHERE type='table'
                  AND name IN ('student','enrollment','registration_import','app_revision','guardian_credential','mock_run','concept');
                """) != 7)
        {
            throw new InvalidOperationException("This file is damaged or uses an unsupported Companion backup schema.");
        }

        using var transaction = backup.BeginTransaction(deferred: true);
        try
        {
            VerifyGuardian(backup, transaction, passphrase);
        }
        catch (StudyException)
        {
            throw new InvalidOperationException("The guardian passphrase for the selected backup was not accepted.");
        }
    }

    private static void WriteProfileFile(string path, string contents)
    {
        string staging = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(staging, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(System.Text.Encoding.UTF8.GetBytes(contents));
                stream.Flush(flushToDisk: true);
            }

            File.Move(staging, path, overwrite: true);
        }
        finally
        {
            File.Delete(staging);
        }
    }
}
