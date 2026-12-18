using System.Windows;
using Abhyas.Desktop.Services;
using WinForms = System.Windows.Forms;

namespace Abhyas.Desktop;

public partial class App : Application
{
    private const string InstanceName = "Abhyas.Desktop.SingleInstance";
    private Mutex? _single;
    private EventWaitHandle? _showSignal;
    private WinForms.NotifyIcon? _tray;
    private MainWindow? _window;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // One copy only. A second launch brings the running window forward.
        _single = new Mutex(true, InstanceName, out bool first);
        _showSignal = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + ".Show");
        if (!first)
        {
            _showSignal.Set();
            Shutdown();
            return;
        }
        new Thread(() =>
        {
            while (_showSignal.WaitOne()) Dispatcher.Invoke(ShowWindow);
        }) { IsBackground = true }.Start();

        // First run after install: start with Windows by default.
        if (e.Args.Contains("--first-run")) Autostart.Enabled = true;

        _window = new MainWindow();
        _window.Show();
        SetupTray();
    }

    private void SetupTray()
    {
        var icon = GetResourceStream(new Uri("pack://application:,,,/Assets/abhyas.ico"))!.Stream;
        var menu = new WinForms.ContextMenuStrip();
        var open = new WinForms.ToolStripMenuItem("Open Abhyās", null, (_, _) => ShowWindow());
        var autostart = new WinForms.ToolStripMenuItem("Start with Windows") { Checked = Autostart.Enabled, CheckOnClick = true };
        autostart.CheckedChanged += (_, _) => Autostart.Enabled = autostart.Checked;
        var quit = new WinForms.ToolStripMenuItem("Quit", null, (_, _) => Quit());
        menu.Items.AddRange([open, autostart, new WinForms.ToolStripSeparator(), quit]);
        _tray = new WinForms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(icon),
            Text = "Abhyās",
            Visible = true,
            ContextMenuStrip = menu,
        };
        _tray.DoubleClick += (_, _) => ShowWindow();
    }

    public void ShowWindow()
    {
        if (_window is null) return;
        _window.Show();
        if (_window.WindowState == WindowState.Minimized) _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    public void NotifyHidden()
    {
        _tray?.ShowBalloonTip(4000, "Abhyās is still running", "The timer and the connection to your tutor keep going. Open it from the tray.", WinForms.ToolTipIcon.Info);
    }

    private void Quit()
    {
        if (_window is not null) _window.AllowClose = true;
        if (_tray is not null) { _tray.Visible = false; _tray.Dispose(); }
        Power.KeepAwake(false);
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _single?.Dispose();
        base.OnExit(e);
    }
}
