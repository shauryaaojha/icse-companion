using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using QRCoder;

namespace Abhyas.Desktop.Services;

/// <summary>Keeps the PC and display awake during a session.</summary>
public static class Power
{
    [Flags]
    private enum ExecutionState : uint
    {
        SystemRequired = 0x00000001,
        DisplayRequired = 0x00000002,
        Continuous = 0x80000000,
    }

    [DllImport("kernel32.dll")]
    private static extern ExecutionState SetThreadExecutionState(ExecutionState flags);

    public static void KeepAwake(bool on) =>
        SetThreadExecutionState(on ? ExecutionState.Continuous | ExecutionState.SystemRequired | ExecutionState.DisplayRequired : ExecutionState.Continuous);
}

/// <summary>A soft temple-bell chime, synthesised as a WAV in memory.</summary>
public static class Chime
{
    private static readonly Lazy<byte[]> Wav = new(Build);

    public static void Play()
    {
        try
        {
            using var player = new SoundPlayer(new MemoryStream(Wav.Value));
            player.Play();
        }
        catch (Exception) { /* sound is optional */ }
    }

    private static byte[] Build()
    {
        const int rate = 44100;
        const double seconds = 3.2;
        int n = (int)(rate * seconds);
        (double f, double a)[] partials = [(523.25, 0.42), (1046.5, 0.16), (1567.98, 0.08)];
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write("RIFF"u8); w.Write(36 + n * 2); w.Write("WAVE"u8);
        w.Write("fmt "u8); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data"u8); w.Write(n * 2);
        for (int i = 0; i < n; i++)
        {
            double t = (double)i / rate;
            double attack = Math.Min(1, t / 0.02);
            double v = 0;
            foreach (var (f, a) in partials) v += a * Math.Sin(2 * Math.PI * f * t) * Math.Exp(-t * (1.3 + f / 1400));
            w.Write((short)(Math.Clamp(v * attack, -1, 1) * short.MaxValue * 0.8));
        }
        w.Flush();
        return ms.ToArray();
    }
}

/// <summary>Start Abhyas when the student signs in to Windows (per-user Run key).</summary>
public static class Autostart
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Name = "Abhyas";

    public static bool Enabled
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(Key);
            return k?.GetValue(Name) is string;
        }
        set
        {
            using var k = Registry.CurrentUser.CreateSubKey(Key);
            if (value) k.SetValue(Name, $"\"{Environment.ProcessPath}\"");
            else k.DeleteValue(Name, false);
        }
    }
}

public static class Qr
{
    public static BitmapImage? Image(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        using var gen = new QRCodeGenerator();
        using var data = gen.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        var png = new PngByteQRCode(data).GetGraphic(8, [0x1d, 0x1a, 0x16], [0xfb, 0xf8, 0xf1], true);
        var img = new BitmapImage();
        img.BeginInit();
        img.CacheOption = BitmapCacheOption.OnLoad;
        img.StreamSource = new MemoryStream(png);
        img.EndInit();
        img.Freeze();
        return img;
    }
}

public static class WisdomStore
{
    public static Wisdom Load()
    {
        using var s = typeof(WisdomStore).Assembly.GetManifestResourceStream("Abhyas.Desktop.Content.wisdom.json")!;
        return System.Text.Json.JsonSerializer.Deserialize<Wisdom>(s, ApiClient.Json)!;
    }
}

/// <summary>
/// Force-closes distracting apps during pledge and focus. ChatGPT, the Windows shell and
/// Abhyas itself are never closed, whatever the guardian's list says.
/// </summary>
public static class FocusGuard
{
    public static readonly string[] DefaultApps = ["brave", "chrome", "msedge", "firefox", "opera", "vivaldi", "WhatsApp", "WhatsApp.Root", "Telegram", "Discord"];

    private static readonly HashSet<string> Protected = new(StringComparer.OrdinalIgnoreCase)
    {
        "chatgpt", "abhyas", "explorer", "msedgewebview2", "dwm", "winlogon", "csrss", "svchost", "system", "taskmgr", "searchhost", "startmenuexperiencehost", "shellexperiencehost",
    };

    private static readonly Dictionary<string, string> Labels = new(StringComparer.OrdinalIgnoreCase)
    {
        ["brave"] = "Brave", ["chrome"] = "Chrome", ["msedge"] = "Edge", ["firefox"] = "Firefox", ["opera"] = "Opera",
        ["vivaldi"] = "Vivaldi", ["whatsapp"] = "WhatsApp", ["whatsapp.root"] = "WhatsApp", ["telegram"] = "Telegram", ["discord"] = "Discord",
    };

    public static string Label(string name) => Labels.TryGetValue(name, out var l) ? l : name;

    /// <summary>Kills every process with a listed name in this Windows session. Returns the labels of what was closed.</summary>
    public static IReadOnlyList<string> CloseBlocked(IEnumerable<string> names)
    {
        int session = System.Diagnostics.Process.GetCurrentProcess().SessionId;
        int self = Environment.ProcessId;
        var closed = new List<string>();
        foreach (var raw in names)
        {
            var name = raw.Trim();
            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) name = name[..^4];
            if (name.Length == 0 || Protected.Contains(name)) continue;
            foreach (var p in System.Diagnostics.Process.GetProcessesByName(name))
            {
                try
                {
                    if (p.Id == self || p.SessionId != session) continue;
                    p.Kill(entireProcessTree: true);
                    var label = Label(name);
                    if (!closed.Contains(label)) closed.Add(label);
                }
                catch (Exception) { /* already gone, or elevated: skip */ }
                finally { p.Dispose(); }
            }
        }
        return closed;
    }
}
