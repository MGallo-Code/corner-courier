using System.Windows;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace CornerCourier;

public partial class CompanionWindow : Window
{
    private readonly Settings _settings;
    private Action? _onBubble;
    private static App TheApp => (App)Application.Current;

    public CompanionWindow(Settings settings)
    {
        InitializeComponent();
        _settings = settings;
        var area = SystemParameters.WorkArea;
        // A saved spot can be on a monitor that is no longer plugged in.
        Left = Math.Clamp(settings.Left ?? area.Right - Width - 16, SystemParameters.VirtualScreenLeft,
            SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - Width);
        Top = Math.Clamp(settings.Top ?? area.Bottom - Height - 8, SystemParameters.VirtualScreenTop,
            SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - Height);
        Bird.MouseLeftButtonDown += Bird_Down;
        KeyDown += (_, e) => { if (e.Key is Key.Enter or Key.Space) TheApp.OpenNewsletter(); };
        ContextMenu.Opened += (_, _) => GetItem.IsEnabled = !TheApp.Busy;
        LocationChanged += (_, _) => { Bubble.HorizontalOffset += 1; Bubble.HorizontalOffset -= 1; }; // makes the bubble follow
    }

    private void Bird_Down(object sender, MouseButtonEventArgs e)
    {
        var (left, top) = (Left, Top);
        DragMove();
        if (Math.Abs(Left - left) + Math.Abs(Top - top) < 4) { TheApp.OpenNewsletter(); return; }
        (_settings.Left, _settings.Top) = (Left, Top);
        Store.Save(_settings);
    }

    public void Say(string title, string text, Action? onClick, bool unread = false)
    {
        BubbleTitle.Text = title;
        BubbleText.Text = text;
        BubbleText.Visibility = text == "" ? Visibility.Collapsed : Visibility.Visible;
        _onBubble = onClick;
        Bubble.IsOpen = true;
        if (unread) Badge.Visibility = Visibility.Visible;
    }

    /// The "brief is ready" bubble: each count followed by its priority dot, in color.
    public void Say(string title, IReadOnlyList<(int Count, string Level)> counts, Action? onClick)
    {
        Say(title, " ", onClick, unread: true);
        BubbleText.Inlines.Clear();
        var first = true;
        foreach (var (count, level) in counts)
        {
            if (!first) BubbleText.Inlines.Add(new Run("    "));
            first = false;
            BubbleText.Inlines.Add(new Run($"{count} "));
            BubbleText.Inlines.Add(new Run("\u25CF") { Foreground = Dot(level), FontSize = 15 });
        }
    }

    private static readonly SolidColorBrush Red = new(Color.FromRgb(0xD3, 0x2F, 0x2F)),
        Yellow = new(Color.FromRgb(0xD9, 0x9A, 0x00)), Green = new(Color.FromRgb(0x2E, 0x9E, 0x4F));
    private static Brush Dot(string level) => level switch { "red" => Red, "yellow" => Yellow, _ => Green };

    /// The newsletter is open, so nothing is waiting any more.
    public void Quiet()
    {
        Bubble.IsOpen = false;
        Badge.Visibility = Visibility.Collapsed;
    }

    private void Bubble_Click(object s, RoutedEventArgs e) { Bubble.IsOpen = false; _onBubble?.Invoke(); }
    private void Dismiss_Click(object s, RoutedEventArgs e) => Bubble.IsOpen = false;
    private void Open_Click(object s, RoutedEventArgs e) => TheApp.OpenNewsletter();
    private void Get_Click(object s, RoutedEventArgs e) => _ = TheApp.GetBrief();
    private void Settings_Click(object s, RoutedEventArgs e) => TheApp.OpenSettings();
    private void Quit_Click(object s, RoutedEventArgs e) => TheApp.Shutdown();
}
