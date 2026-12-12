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
        var refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        var clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        refreshTimer.Tick += async (_, _) => await shell.Dashboard.RefreshAsync();
        clockTimer.Tick += (_, _) => shell.Dashboard.UpdateClock();
        Loaded += async (_, _) =>
        {
            refreshTimer.Start();
            clockTimer.Start();
            await shell.Dashboard.RefreshAsync();
        };
        Closed += (_, _) =>
        {
            refreshTimer.Stop();
            clockTimer.Stop();
        };
    }
}
