using System.Windows;
using System.Windows.Threading;
using Companion.Contracts.Local;
using Companion.Desktop.Features.Onboarding;

namespace Companion.Desktop;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        var shell = new ShellViewModel(new OnboardingDraftStore(LocalProfile.DirectoryPath));
        DataContext = shell;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        timer.Tick += async (_, _) => await shell.Dashboard.RefreshAsync();
        Loaded += async (_, _) =>
        {
            timer.Start();
            await shell.Dashboard.RefreshAsync();
        };
        Closed += (_, _) => timer.Stop();
    }
}
