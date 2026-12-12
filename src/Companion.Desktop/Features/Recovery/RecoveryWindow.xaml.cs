using System.ComponentModel;
using System.IO;
using System.Windows;
using Microsoft.Win32;
using Companion.Contracts.Local;

namespace Companion.Desktop.Features.Recovery;

public partial class RecoveryWindow : Window
{
    private string? selectedBackup;
    private bool running;

    public RecoveryWindow() => InitializeComponent();

    private void ChooseBackup(object sender, RoutedEventArgs e)
    {
        if (running)
            return;

        string path = Path.Combine(LocalProfile.DirectoryPath, "Backups");
        var picker = new OpenFileDialog
        {
            Title = "Select a verified Companion backup",
            InitialDirectory = Directory.Exists(path) ? path : "",
            Filter = "Companion backup (*.db)|*.db",
            Multiselect = false,
            CheckFileExists = true
        };

        if (picker.ShowDialog(this) == true)
        {
            selectedBackup = picker.FileName;
            BackupLabel.Text = picker.FileName;
        }
    }

    private async void RestoreBackup(object sender, RoutedEventArgs e)
    {
        if (running)
            return;
        if (selectedBackup is null || Confirmed.IsChecked != true || Passphrase.Password.Length < 8)
        {
            Status.Text = "Choose a backup, enter its guardian passphrase and confirm the replacement.";
            return;
        }

        running = true;
        RestoreButton.IsEnabled = false;
        string passphrase = Passphrase.Password;
        string backup = selectedBackup;
        Passphrase.Clear();

        try
        {
            Status.Text = "Stopping the local broker…";
            var stopped = await RunBrokerAsync("--shutdown-local");
            if (stopped.ExitCode != 0)
            {
                Status.Text = stopped.Error;
                return;
            }

            Status.Text = "Validating and restoring the backup…";
            var result = await RunBrokerAsync("--restore", backup, passphrase);
            Status.Text = result.ExitCode == 0
                ? "Backup restored. Close this window and open ICSE Companion from Start."
                : result.Error;
            if (result.ExitCode == 0)
                Confirmed.IsChecked = false;
        }
        catch (Exception exception) when (exception is IOException or Win32Exception or UnauthorizedAccessException)
        {
            Status.Text = "Recovery could not connect to the local broker. Close Companion and try again.";
        }
        finally
        {
            running = false;
            RestoreButton.IsEnabled = true;
        }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (running)
            e.Cancel = true;
        base.OnClosing(e);
    }

    private static async Task<(int ExitCode, string Error)> RunBrokerAsync(string operation, string? backup = null, string? password = null)
    {
        using var process = InstalledBroker.Start(operation, backup, redirect: true);
        Task<string> stdout = process.StandardOutput.ReadToEndAsync();
        Task<string> stderr = process.StandardError.ReadToEndAsync();

        if (password is not null)
            await process.StandardInput.WriteLineAsync(password);
        process.StandardInput.Close();

        await process.WaitForExitAsync();
        await stdout;
        string error = await stderr;
        return (process.ExitCode, string.IsNullOrWhiteSpace(error) ? "Recovery could not complete." : error.Trim());
    }
}
