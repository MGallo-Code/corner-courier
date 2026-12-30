using System.Globalization;
using System.Windows;
using Microsoft.Win32;

namespace CornerCourier;

public partial class SettingsWindow : ChromeWindow
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private readonly Settings _settings;
    private string _folder;

    public SettingsWindow(Settings settings)
    {
        InitializeComponent();
        _settings = settings;
        _folder = settings.Folder;
        Prompt.Text = settings.Prompt;
        var times = Enumerable.Range(0, 48).Select(i => TimeSpan.FromMinutes(i * 30)).Append(settings.Time).Distinct().Order();
        foreach (var t in times) Time.Items.Add(new KeyValuePair<TimeSpan, string>(t, DateTime.Today.Add(t).ToString("h:mm tt", CultureInfo.GetCultureInfo("en-US"))));
        (Time.DisplayMemberPath, Time.SelectedValuePath, Time.SelectedValue) = ("Value", "Key", settings.Time);
        Weekdays.IsChecked = settings.WeekdaysOnly;
        Startup.IsChecked = settings.StartWithWindows;
        More.IsExpanded = _folder != "";
        ShowFolder();
    }

    private void ShowFolder()
    {
        FolderName.Text = _folder == "" ? "Choose folder" : _folder;
        ClearFolder.Visibility = _folder == "" ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Folder_Click(object s, RoutedEventArgs e)
    {
        var pick = new OpenFolderDialog();
        if (pick.ShowDialog(this) == true) { _folder = pick.FolderName; ShowFolder(); }
    }

    private void Clear_Click(object s, RoutedEventArgs e) { _folder = ""; ShowFolder(); }
    private void Cancel_Click(object s, RoutedEventArgs e) => Close();

    private void Save_Click(object s, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Prompt.Text))
        {
            (Problem.Text, Problem.Visibility) = ("Enter what to ask Copilot.", Visibility.Visible);
            Prompt.Focus();
            return;
        }
        if (_folder != _settings.Folder) _settings.FolderSeenUtc = DateTime.UtcNow; // only briefs saved from now on
        _settings.Folder = _folder;
        _settings.Prompt = Prompt.Text.Trim();
        _settings.Time = (TimeSpan)Time.SelectedValue;
        _settings.WeekdaysOnly = Weekdays.IsChecked == true;
        _settings.StartWithWindows = Startup.IsChecked == true;
        _settings.SetUp = true;
        Store.Save(_settings);
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (_settings.StartWithWindows) key.SetValue("CornerCourier", $"\"{Environment.ProcessPath}\"");
        else key.DeleteValue("CornerCourier", false);
        Close();
    }
}
