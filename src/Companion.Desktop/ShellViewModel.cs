using CommunityToolkit.Mvvm.ComponentModel;
using Companion.Desktop.Features.Dashboard;
using Companion.Desktop.Features.Onboarding;
using Companion.Desktop.Features.Mocks;
using Companion.Desktop.Features.Review;

namespace Companion.Desktop;

public enum ShellPage { Setup, Now, Progress, Next, Revision, Mistakes, Calendar, Library, Mocks }

internal sealed partial class ShellViewModel : ObservableObject
{
    public ShellViewModel(OnboardingDraftStore store)
    {
        Onboarding = new OnboardingViewModel(store);
        Dashboard = new DashboardViewModel(store);
        Mocks.ActiveChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(NavigationEnabled));
            if (Mocks.ShowActive)
                Page = ShellPage.Mocks;
        };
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
    public ReviewViewModel Review { get; } = new();
    public MocksViewModel Mocks { get; } = new();
    public bool ShowMocks => Page == ShellPage.Mocks;
    public bool NavigationEnabled => !Mocks.ShowActive;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSetup), nameof(ShowNow), nameof(ShowProgress), nameof(ShowNext))]
    [NotifyPropertyChangedFor(nameof(ShowRevision), nameof(ShowMistakes), nameof(ShowCalendar), nameof(ShowLibrary), nameof(ShowReview), nameof(ShowMocks))]
    private ShellPage page;

    public bool ShowSetup => Page == ShellPage.Setup;
    public bool ShowNow => Page == ShellPage.Now;
    public bool ShowProgress => Page == ShellPage.Progress;
    public bool ShowNext => Page == ShellPage.Next;
    public bool ShowRevision => Page == ShellPage.Revision;
    public bool ShowMistakes => Page == ShellPage.Mistakes;
    public bool ShowCalendar => Page == ShellPage.Calendar;
    public bool ShowLibrary => Page == ShellPage.Library;
    public bool ShowReview => ShowRevision || ShowMistakes || ShowCalendar;

    partial void OnPageChanged(ShellPage value)
    {
        if (Mocks.ShowActive && value != ShellPage.Mocks)
        {
            Page = ShellPage.Mocks;
            return;
        }
        if (value is ShellPage.Progress or ShellPage.Next or ShellPage.Revision or ShellPage.Mistakes or ShellPage.Calendar or ShellPage.Library or ShellPage.Mocks
            && Review.RefreshCommand.CanExecute(null))
        {
            Review.RefreshCommand.Execute(null);
        }
    }
}
