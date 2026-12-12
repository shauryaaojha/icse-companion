using System.ComponentModel;
using System.IO;
using System.Windows;
using Companion.Contracts.Local;
using Companion.Desktop.Features.Recovery;

namespace Companion.Desktop;

public partial class App : Application
{
    private Mutex? installedInstance;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        if (InstalledBroker.IsInstalled)
        {
            installedInstance = new Mutex(false, @"Local\ICSE.Companion.Desktop.Windows", out bool firstInstance);
            if (!firstInstance)
            {
                MessageBox.Show("ICSE Companion is already open. Close that window before opening recovery.",
                    "ICSE Companion", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }
        }

        if (e.Args is ["--recover"])
        {
            if (!InstalledBroker.IsInstalled)
            {
                MessageBox.Show("Open recovery from the installed Companion.", "ICSE Companion");
                Shutdown(2);
                return;
            }

            OpenWindow(new RecoveryWindow());
            return;
        }

        if (InstalledBroker.IsInstalled)
            await StartInstalledBrokerAsync();

        OpenWindow(new MainWindow());
    }

    protected override void OnExit(ExitEventArgs e)
    {
        installedInstance?.Dispose();
        base.OnExit(e);
    }

    private void OpenWindow(Window window)
    {
        MainWindow = window;
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        window.Show();
    }

    private static async Task StartInstalledBrokerAsync()
    {
        // Probe only if another process holds the profile lock. A new install can start immediately.
        string path = Path.Combine(LocalProfile.DirectoryPath, "broker.lock");
        if (File.Exists(path))
        {
            try
            {
                using var probe = File.Open(path, FileMode.Open, FileAccess.Write, FileShare.None);
            }
            catch (IOException)
            {
                return;
            }
            catch (UnauthorizedAccessException)
            {
                return;
            }
        }

        try
        {
            using var process = InstalledBroker.Start("--local");
            await new LocalBrokerClient().GetSnapshotAsync(null, CancellationToken.None);
        }
        catch (Exception exception) when (exception is IOException or Win32Exception or OperationCanceledException or InvalidDataException
            or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            // The main window continues to show the persistent local-profile status.
        }
    }
}
