using Companion.Contracts.Local;
using Companion.Contracts.Study;
using Microsoft.Data.Sqlite;

namespace Companion.Infrastructure.Sqlite;

public sealed partial class StudyDatabase
{
    private StudyReply BackupStudy(GuardianBackup input)
    {
        VerifyGuardian(input.GuardianCode);
        Require(input.RequestId != Guid.Empty, "INVALID_INPUT", "A non-empty backup request ID is required.");

        string directory = Path.Combine(Path.GetDirectoryName(databasePath)!, "Backups");
        Directory.CreateDirectory(directory);
        string destination = Path.Combine(directory, $"companion-{input.RequestId:N}.db");

        using var source = Open();
        if (!File.Exists(destination))
            SaveDatabaseCopy(source, destination);

        long revision = (long)RunScalar(source, null, "SELECT revision FROM app_revision WHERE id=1;");
        return Success(revision, new SavedBackup(destination));
    }

    private static void SaveDatabaseCopy(SqliteConnection source, string path)
    {
        string staging = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var backup = new SqliteConnection(new SqliteConnectionStringBuilder
            {
                DataSource = staging,
                ForeignKeys = true,
                Pooling = false
            }.ToString()))
            {
                backup.Open();
                source.BackupDatabase(backup);
                if ((string)RunScalar(backup, null, "PRAGMA quick_check;") != "ok" ||
                    OptionalScalar(backup, null, "PRAGMA foreign_key_check;") is not null)
                    throw new InvalidOperationException("The database backup failed validation.");
            }
            File.Move(staging, path);
        }
        finally
        {
            File.Delete(staging);
        }
    }
}
