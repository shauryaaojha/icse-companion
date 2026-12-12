using System.Text.Json;
using Companion.Contracts.Local;

namespace Companion.Service.Local;

internal static class LocalShutdown
{
    public static FileStream OpenProfileLock() =>
        new(Path.Combine(LocalProfile.DirectoryPath, "broker.lock"),
            FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);

    public static async Task<int> RunAsync()
    {
        if (!Directory.Exists(LocalProfile.DirectoryPath))
            return 0;

        try
        {
            if (IsStopped())
                return 0;

            try
            {
                LocalResponse response = await new LocalBrokerClient().SendShutdownAsync(CancellationToken.None);
                if (response.Error is { } error)
                    throw new IOException(error);
            }
            catch (Exception exception) when (exception is IOException or OperationCanceledException or InvalidDataException or JsonException)
            {
                if (!IsStopped())
                    throw new IOException("The Companion broker is running but could not be stopped.", exception);
                return 0;
            }

            for (int attempt = 0; attempt < 40; attempt++)
            {
                if (IsStopped())
                    return 0;
                await Task.Delay(100);
            }

            Console.Error.WriteLine("The Companion broker did not release the profile lock.");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine(exception.Message);
        }
        return 1;
    }

    private static bool IsStopped()
    {
        try
        {
            using var profileLock = OpenProfileLock();
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
