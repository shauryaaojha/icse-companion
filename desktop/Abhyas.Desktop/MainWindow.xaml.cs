using System.ComponentModel;
using System.Windows;
using Abhyas.Desktop.ViewModels;

namespace Abhyas.Desktop;

public partial class MainWindow : Window
{
    public static readonly DependencyProperty FullscreenLabelProperty =
        DependencyProperty.Register(nameof(FullscreenLabel), typeof(string), typeof(MainWindow), new PropertyMetadata("Exit full screen"));

    public string FullscreenLabel { get => (string)GetValue(FullscreenLabelProperty); set => SetValue(FullscreenLabelProperty, value); }

    /// <summary>Set by the tray's Quit. Otherwise closing only hides the window.</summary>
    public bool AllowClose { get; set; }

    private readonly MainViewModel _vm = new();
    private bool _fullscreen;
    private bool _hintShown;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        _vm.StudyModeChanged += study => SetFullscreen(study);
        Loaded += (_, _) => { if (_vm.Screen == Screen.Pair) CodeBox.Focus(); };
    }

    /// <summary>Study mode fills the screen and stays on top; planning mode is a normal window.</summary>
    private static readonly bool Windowed = Environment.GetEnvironmentVariable("ABHYAS_WINDOWED") == "1";

    private void SetFullscreen(bool on)
    {
        if (Windowed) on = false; // test runs: never cover the screen
        _fullscreen = on;
        FullscreenLabel = on ? "Exit full screen" : "Full screen";
        if (on)
        {
            WindowState = WindowState.Normal; // re-apply so the taskbar is covered
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            Topmost = true;
            WindowState = WindowState.Maximized;
            if (!IsVisible) ((App)Application.Current).ShowWindow();
        }
        else
        {
            Topmost = false;
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            WindowState = WindowState.Normal;
        }
    }

    private void ToggleFullscreen(object sender, RoutedEventArgs e) => SetFullscreen(!_fullscreen);

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!AllowClose)
        {
            // Keep running in the tray so the tutor can still reach the laptop.
            e.Cancel = true;
            Hide();
            if (!_hintShown) { _hintShown = true; ((App)Application.Current).NotifyHidden(); }
        }
        base.OnClosing(e);
    }
}
