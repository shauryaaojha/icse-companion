using CommunityToolkit.Mvvm.ComponentModel;
using Companion.Desktop.Features.Dashboard;
using Companion.Desktop.Features.Onboarding;

namespace Companion.Desktop;

public enum ShellPage { Setup, Now, Progress, Next }

internal sealed partial class ShellViewModel : ObservableObject
{
    public ShellViewModel(OnboardingDraftStore store)
    {
        Onboarding = new OnboardingViewModel(store);
        Dashboard = new DashboardViewModel(store);
        page = Onboarding.IsComplete ? ShellPage.Now : ShellPage.Setup;
        Onboarding.Completed += async (_, _) =>
        {
            Page = ShellPage.Now;
            await Dashboard.RefreshAsync();
        };
    }

    public ShellPage[] Pages { get; } = Enum.GetValues<ShellPage>();
    public OnboardingViewModel Onboarding { get; }
    public DashboardViewModel Dashboard { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSetup), nameof(ShowNow), nameof(ShowProgress), nameof(ShowNext))]
    private ShellPage page;

    public bool ShowSetup => Page == ShellPage.Setup;
    public bool ShowNow => Page == ShellPage.Now;
    public bool ShowProgress => Page == ShellPage.Progress;
    public bool ShowNext => Page == ShellPage.Next;
}
