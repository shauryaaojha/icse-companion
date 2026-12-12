using System.Diagnostics;
using System.IO;
using System.Text;

namespace Companion.Desktop;

internal static class InstalledBroker
{
    public static string ExecutablePath => Path.Combine(
        AppContext.BaseDirectory, "..", "Broker", "Companion.Service.exe");

    public static bool IsInstalled => File.Exists(ExecutablePath);

    public static Process Start(string operation, string? backup = null, bool redirect = false)
    {
        var startup = new ProcessStartInfo(Path.GetFullPath(ExecutablePath))
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = redirect,
            RedirectStandardOutput = redirect,
            RedirectStandardError = redirect,
            StandardInputEncoding = redirect ? new UTF8Encoding(false) : null,
            StandardOutputEncoding = redirect ? Encoding.UTF8 : null,
            StandardErrorEncoding = redirect ? Encoding.UTF8 : null
        };
        startup.ArgumentList.Add(operation);
        if (backup is not null)
            startup.ArgumentList.Add(backup);
        return Process.Start(startup) ?? throw new IOException("Could not start the Companion broker.");
    }
}
