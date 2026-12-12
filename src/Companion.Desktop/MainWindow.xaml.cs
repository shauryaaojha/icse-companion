using System.Windows;
using System.Windows.Threading;
using Companion.Contracts.Local;
using Microsoft.Win32;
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
        refreshTimer.Tick += async (_, _) =>
        {
            await shell.Mocks.RefreshAsync();
            await shell.Dashboard.RefreshAsync();
        };
        clockTimer.Tick += (_, _) =>
        {
            shell.Dashboard.UpdateClock();
            shell.Mocks.UpdateClock();
        };
        Loaded += async (_, _) =>
        {
            refreshTimer.Start();
            clockTimer.Start();
            await shell.Mocks.RefreshAsync();
            await shell.Dashboard.RefreshAsync();
        };
        SessionSwitchEventHandler sessionSwitch = (_, args) =>
        {
            if (args.Reason == SessionSwitchReason.SessionLock)
                _ = Dispatcher.InvokeAsync(shell.Dashboard.PauseForInactivityAsync);
        };
        PowerModeChangedEventHandler powerChange = (_, args) =>
        {
            if (args.Mode == PowerModes.Suspend)
                _ = Dispatcher.InvokeAsync(shell.Dashboard.PauseForInactivityAsync);
        };
        SystemEvents.SessionSwitch += sessionSwitch;
        SystemEvents.PowerModeChanged += powerChange;
        Closed += (_, _) =>
        {
            refreshTimer.Stop();
            clockTimer.Stop();
            SystemEvents.SessionSwitch -= sessionSwitch;
            SystemEvents.PowerModeChanged -= powerChange;
        };
    }
}
