using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace CornerCourier;

public partial class App : Application
{
    private const int MaxTries = 3;
    private static Task<CoreWebView2Environment>? _browser;
    private Mutex? _only;
    private Settings _settings = new();
    private CompanionWindow _companion = null!;
    private NewsletterWindow? _news;
    private SettingsWindow? _settingsWindow;
    private CopilotRunner? _runner;
    private int _tries;
    private DateTime _nextTry;

    public bool Busy => _runner is not null;
    public event Action? BusyChanged;

    public static string Resource(string name)
    {
        using var r = new StreamReader(typeof(App).Assembly.GetManifestResourceStream(name)!);
        return r.ReadToEnd();
    }

    /// One browser profile for the whole app, signed in with the PC's own work account where Windows allows it.
    public static Task<CoreWebView2Environment> Browser() => _browser ??= CoreWebView2Environment.CreateAsync(
        null, Path.Combine(Store.Dir, "browser"), new CoreWebView2EnvironmentOptions
        {
            AllowSingleSignOnUsingOSPrimaryAccount = true,
            // Keep the off-screen Copilot page running at full speed.
            AdditionalBrowserArguments = "--disable-features=CalculateNativeWinOcclusion --disable-renderer-backgrounding --disable-background-timer-throttling"
        });

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _only = new Mutex(true, "CornerCourier " + Store.Dir.ToLowerInvariant().Replace('\\', '/'), out var first);
        if (!first) { Shutdown(); return; }

        _settings = Store.Load();
        _companion = new CompanionWindow(_settings);
        _companion.Show();
        if (e.Args.Contains("--sample")) { Deliver(Resource("sample-brief.md")); return; }
        if (!_settings.SetUp) OpenSettings();

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(20) };
        timer.Tick += (_, _) => Check();
        timer.Start();
        Check();
    }

    private void Check()
    {
        if (!_settings.SetUp) return;
        CheckFolder();
        var now = DateTime.Now;
        var dayOff = _settings.WeekdaysOnly && now.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        if (Busy || dayOff || _settings.LastRunDate == now.Date || now.TimeOfDay < _settings.Time || now < _nextTry) return;
        _ = GetBrief(scheduled: true);
    }

    private void CheckFolder()
    {
        if (_settings.Folder == "") return;
        try
        {
            var file = new DirectoryInfo(_settings.Folder).EnumerateFiles()
                .Where(f => f.Extension.ToLowerInvariant() is ".md" or ".txt" && f.Length is > 0 and < 1_000_000
                            && f.LastWriteTimeUtc > _settings.FolderSeenUtc && f.LastWriteTimeUtc < DateTime.UtcNow.AddSeconds(-3))
                .MaxBy(f => f.LastWriteTimeUtc);
            if (file is null) return;
            var text = File.ReadAllText(file.FullName);
            _settings.FolderSeenUtc = file.LastWriteTimeUtc;
            Store.Save(_settings);
            Deliver(text);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // still syncing: try again next time
    }

    public async Task GetBrief(bool scheduled = false)
    {
        if (Busy) return;
        _runner = new CopilotRunner(_settings);
        _runner.SignInNeeded += () => _companion.Say("Sign in to Copilot", "Then your brief will arrive on its own.", () => _runner?.ShowWindow());
        BusyChanged?.Invoke();
        if (!scheduled) _companion.Say("Getting your brief…", "", null);
        try
        {
            var text = await _runner.RunAsync();
            _settings.LastRunDate = DateTime.Today;
            _tries = 0;
            Store.Save(_settings);
            Deliver(text);
        }
        catch (Exception e)
        {
            var reason = e is BriefException ? e.Message : "Copilot couldn't be opened.";
            if (scheduled && ++_tries < MaxTries) _nextTry = DateTime.Now.AddMinutes(10);
            else
            {
                if (scheduled) { _settings.LastRunDate = DateTime.Today; _tries = 0; Store.Save(_settings); }
                _companion.Say("No brief yet", reason + " Click to try again.", () => _ = GetBrief());
            }
        }
        finally { _runner = null; BusyChanged?.Invoke(); }
    }

    private void Deliver(string text)
    {
        Store.Add(text);
        _news?.Reload();
        _companion.Say("Your brief is ready", Brief.Summary(text), OpenNewsletter, unread: true);
    }

    public void OpenNewsletter()
    {
        _companion.Quiet();
        if (_news is null) { _news = new NewsletterWindow(this); _news.Closed += (_, _) => _news = null; _news.Show(); }
        if (_news.WindowState == WindowState.Minimized) _news.WindowState = WindowState.Normal;
        _news.Activate();
    }

    public void OpenSettings()
    {
        if (_settingsWindow is not null) { _settingsWindow.Activate(); return; }
        _settingsWindow = new SettingsWindow(_settings);
        _settingsWindow.Closed += (_, _) => { _settingsWindow = null; Check(); };
        _settingsWindow.Show();
    }
}
