using Companion.Service.Diagnostics;
using Companion.Service.Local;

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
    or Microsoft.Data.Sqlite.SqliteException)
{
    Console.Error.WriteLine($"Companion broker could not run. {exception.Message}");
    return 1;
}

return 0;
