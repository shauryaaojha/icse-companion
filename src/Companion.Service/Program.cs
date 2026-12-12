using Companion.Contracts.Local;
using Companion.Infrastructure.Sqlite;
using Companion.Service.Diagnostics;
using Companion.Service.Local;

if (args is ["--shutdown-local"])
{
    Console.OutputEncoding = new System.Text.UTF8Encoding(false);
    return await LocalShutdown.RunAsync();
}

if (args is ["--restore", var backup])
{
    Console.InputEncoding = new System.Text.UTF8Encoding(false);
    Console.OutputEncoding = new System.Text.UTF8Encoding(false);
    return Restore(backup);
}

if (args is not ["--fixture"] and not ["--local"])
{
    Console.Error.WriteLine("Use --local for the Home broker or --fixture for the development diagnostic.");
    return 2;
}

using var shutdown = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    shutdown.Cancel();
};

try
{
    if (args[0] == "--local")
        await new LocalPipeServer().RunAsync(shutdown.Token);
    else
        await new FixturePipeServer().RunAsync(shutdown.Token);
}
catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException
    or Microsoft.Data.Sqlite.SqliteException or System.Text.Json.JsonException)
{
    Console.Error.WriteLine($"Companion broker could not run. {exception.Message}");
    return 1;
}

return 0;

static int Restore(string backup)
{
    try
    {
        string profile = LocalProfile.DirectoryPath;
        Directory.CreateDirectory(profile);
        using var profileLock = LocalShutdown.OpenProfileLock();
        string password = Console.ReadLine() ?? "";
        StudyDatabase.RestoreBackup(profile, backup, password);
        Console.WriteLine("Backup restored. The prior profile is retained under Backups.");
        return 0;
    }
    catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidOperationException
        or ArgumentException or Microsoft.Data.Sqlite.SqliteException or System.Text.Json.JsonException)
    {
        Console.Error.WriteLine(exception.Message);
        return 1;
    }
}
