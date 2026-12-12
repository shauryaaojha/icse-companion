using System.Windows;
using System.Windows.Controls;

namespace Companion.Desktop.Features.Mocks;

public partial class MocksView : UserControl
{
    public MocksView() => InitializeComponent();

    private async void ConfigureGuardian(object sender, RoutedEventArgs e)
    {
        if (DataContext is ShellViewModel shell)
        {
            string passphrase = SetupCode.Password;
            SetupCode.Clear();
            await shell.Mocks.ConfigureAsync(passphrase);
        }
    }

    private async void ReservePaper(object sender, RoutedEventArgs e)
    {
        if (DataContext is ShellViewModel shell)
        {
            string passphrase = ReserveCode.Password;
            ReserveCode.Clear();
            await shell.Mocks.ReserveAsync(passphrase);
        }
    }

    private async void CreateBackup(object sender, RoutedEventArgs e)
    {
        if (DataContext is ShellViewModel shell)
        {
            string passphrase = BackupCode.Password;
            BackupCode.Clear();
            await shell.Mocks.BackupAsync(passphrase);
        }
    }

    private async void RecordScore(object sender, RoutedEventArgs e)
    {
        if (DataContext is ShellViewModel shell)
        {
            string passphrase = ScoreCode.Password;
            ScoreCode.Clear();
            await shell.Mocks.ScoreAsync(passphrase);
        }
    }
}
