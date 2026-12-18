using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Abhyas.Desktop.Services;

namespace Abhyas.Desktop.Controls;

/// <summary>A shloka: Sanskrit, meaning, what it means at the desk, source.</summary>
public sealed class VerseView : StackPanel
{
    public static readonly DependencyProperty VerseProperty = DependencyProperty.Register(nameof(Verse), typeof(Verse), typeof(VerseView), new PropertyMetadata(null, (d, _) => ((VerseView)d).Build()));
    public static readonly DependencyProperty LargeProperty = DependencyProperty.Register(nameof(Large), typeof(bool), typeof(VerseView), new PropertyMetadata(false, (d, _) => ((VerseView)d).Build()));
    public static readonly DependencyProperty CompactProperty = DependencyProperty.Register(nameof(Compact), typeof(bool), typeof(VerseView), new PropertyMetadata(false, (d, _) => ((VerseView)d).Build()));

    public Verse? Verse { get => (Verse?)GetValue(VerseProperty); set => SetValue(VerseProperty, value); }
    public bool Large { get => (bool)GetValue(LargeProperty); set => SetValue(LargeProperty, value); }
    public bool Compact { get => (bool)GetValue(CompactProperty); set => SetValue(CompactProperty, value); }

    private void Build()
    {
        Children.Clear();
        if (Verse is null) return;
        double sk = Large ? 30 : Compact ? 17 : 21;
        Children.Add(Text(Verse.Sanskrit, "Deva", sk, "Ink", lineHeight: sk * 1.55));
        Children.Add(Text(Verse.Meaning, "Display", Compact ? 15 : 18, "Ink2", italic: true, top: 14));
        Children.Add(Text(Verse.ForStudy, "Ui", Compact ? 13 : 14, "Ink2", top: 6));
        var src = Text(Verse.Source.ToUpperInvariant(), "Ui", 11, "Ink3", top: 10);
        src.FontWeight = FontWeights.SemiBold;
        Children.Add(src);
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(600)));
    }

    private TextBlock Text(string s, string font, double size, string brush, bool italic = false, double top = 0, double? lineHeight = null)
    {
        var t = new TextBlock { Text = s, FontSize = size, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, top, 0, 0), FontStyle = italic ? FontStyles.Italic : FontStyles.Normal };
        t.SetResourceReference(TextBlock.FontFamilyProperty, font);
        t.SetResourceReference(TextBlock.ForegroundProperty, brush);
        if (lineHeight is double lh) { t.LineHeight = lh; t.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; }
        return t;
    }
}

/// <summary>Session progress as an incense stick burning down, with a glowing ember.</summary>
public sealed class IncenseBar : Canvas
{
    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(nameof(Progress), typeof(double), typeof(IncenseBar), new PropertyMetadata(0.0, (d, _) => ((IncenseBar)d).Layout()));
    public double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }

    private readonly Rectangle _track = new() { Height = 3, RadiusX = 1.5, RadiusY = 1.5 };
    private readonly Rectangle _burnt = new() { Height = 3, RadiusX = 1.5, RadiusY = 1.5 };
    private readonly Ellipse _ember = new() { Width = 10, Height = 10 };

    public IncenseBar()
    {
        Height = 12;
        ClipToBounds = false;
        _track.SetResourceReference(Shape.FillProperty, "RuleStrong");
        _burnt.SetResourceReference(Shape.FillProperty, "Ink3");
        _ember.SetResourceReference(Shape.FillProperty, "Ember");
        _ember.Effect = new DropShadowEffect { Color = Color.FromRgb(0xF0, 0x8A, 0x3C), BlurRadius = 22, ShadowDepth = 0, Opacity = 0.9 };
        Children.Add(_track);
        Children.Add(_burnt);
        Children.Add(_ember);
        SizeChanged += (_, _) => Layout();
        Loaded += (_, _) =>
        {
            var pulse = new DoubleAnimation(1, 0.72, TimeSpan.FromSeconds(1.4)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() };
            _ember.BeginAnimation(OpacityProperty, pulse);
        };
    }

    private void Layout()
    {
        var w = ActualWidth;
        var x = Math.Clamp(Progress, 0, 1) * w;
        _track.Width = w;
        _burnt.Width = x;
        SetTop(_track, 4.5);
        SetTop(_burnt, 4.5);
        SetLeft(_ember, x - 5);
        SetTop(_ember, 1);
    }
}

/// <summary>Press and hold for 1.4 s to fire the command: the pledge is a deliberate act.</summary>
public sealed class HoldButton : Button
{
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(nameof(Fill), typeof(double), typeof(HoldButton), new PropertyMetadata(0.0));
    public double Fill { get => (double)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    private bool _fired;

    protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e) { e.Handled = true; Begin(); }
    protected override void OnPreviewMouseLeftButtonUp(MouseButtonEventArgs e) { e.Handled = true; Cancel(); }
    protected override void OnMouseLeave(MouseEventArgs e) { base.OnMouseLeave(e); Cancel(); }
    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if ((e.Key is Key.Space or Key.Enter) && !e.IsRepeat) { e.Handled = true; Begin(); }
    }
    protected override void OnPreviewKeyUp(KeyEventArgs e)
    {
        if (e.Key is Key.Space or Key.Enter) { e.Handled = true; Cancel(); }
    }

    private void Begin()
    {
        _fired = false;
        var a = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(1400));
        a.Completed += (_, _) =>
        {
            if (_fired || Fill < 0.999) return;
            _fired = true;
            if (Command?.CanExecute(CommandParameter) == true) Command.Execute(CommandParameter);
        };
        BeginAnimation(FillProperty, a);
    }

    private void Cancel()
    {
        if (_fired) return;
        BeginAnimation(FillProperty, null);
        Fill = 0;
    }
}

public sealed class ScreenToVisibility : IValueConverter
{
    public object Convert(object value, Type t, object parameter, CultureInfo c) =>
        string.Equals(value?.ToString(), parameter?.ToString(), StringComparison.Ordinal) ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type t, object parameter, CultureInfo c) => throw new NotSupportedException();
}

public sealed class BoolToVisibility : IValueConverter
{
    public bool Invert { get; set; }
    public object Convert(object value, Type t, object parameter, CultureInfo c) => (value is true) ^ Invert ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type t, object parameter, CultureInfo c) => throw new NotSupportedException();
}

public sealed class TextToVisibility : IValueConverter
{
    public object Convert(object value, Type t, object parameter, CultureInfo c) => string.IsNullOrWhiteSpace(value as string) ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object value, Type t, object parameter, CultureInfo c) => throw new NotSupportedException();
}

public sealed class Inverse : IValueConverter
{
    public static readonly Inverse Instance = new();
    public object Convert(object value, Type t, object parameter, CultureInfo c) => value is not true;
    public object ConvertBack(object value, Type t, object parameter, CultureInfo c) => value is not true;
}

/// <summary>Visible on the night-desk study screens.</summary>
public sealed class StudyVisibility : IValueConverter
{
    public static readonly StudyVisibility Instance = new();
    public object Convert(object value, Type t, object parameter, CultureInfo c) =>
        value?.ToString() is "Pledge" or "Focus" or "Break" or "Proof" ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type t, object parameter, CultureInfo c) => throw new NotSupportedException();
}
