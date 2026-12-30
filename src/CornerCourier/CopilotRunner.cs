using System.Text.Json;
using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace CornerCourier;

public class BriefException(string message) : Exception(message);

/// Opens Copilot in the app's own browser window, asks for the brief and reads the answer.
/// The window stays off screen unless the user has to sign in.
public class CopilotRunner(Settings settings)
{
    private static readonly TimeSpan PageWait = TimeSpan.FromSeconds(45), SignInWait = TimeSpan.FromMinutes(10),
        AnswerWait = TimeSpan.FromMinutes(6);
    private const int SettledPolls = 5, MinLength = 200;
    private ChromeWindow? _window;
    private WebView2? _web;
    private bool _offline;

    public event Action? SignInNeeded;

    public void ShowWindow()
    {
        if (_window is null) return;
        _window.ShowInTaskbar = true;
        _window.Left = (SystemParameters.WorkArea.Width - _window.Width) / 2;
        _window.Top = (SystemParameters.WorkArea.Height - _window.Height) / 2;
        _window.Activate();
    }

    private void HideWindow()
    {
        if (_window is null) return;
        _window.ShowInTaskbar = false;
        _window.Left = -20000;
    }

    public async Task<string> RunAsync()
    {
        try
        {
            await OpenAsync();
            if (!await WaitUntil(ReadyAsync, PageWait))
            {
                SignInNeeded?.Invoke();
                if (!await WaitUntil(ReadyAsync, SignInWait)) throw new BriefException("Copilot needs you to sign in.");
                HideWindow();
            }
            await AskAsync();
            return await ReadAnswerAsync();
        }
        finally { Close(); }
    }

    private async Task OpenAsync()
    {
        _web = new WebView2 { Margin = new Thickness(6, 0, 6, 6) };
        _window = new ChromeWindow
        {
            Title = "Copilot", Width = 1100, Height = 800, Left = -20000, Top = 100, Content = _web,
            ShowInTaskbar = false, ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual
        };
        _window.Closed += (_, _) => _window = null;
        _window.Show();
        await _web.EnsureCoreWebView2Async(await App.Browser());
        _web.CoreWebView2.Settings.AreDefaultScriptDialogsEnabled = false; // a pop-up would freeze the page off screen
        await _web.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(App.Resource("copilot.js"));
        // Show the real site name, so people can see whose page they are signing in to.
        _web.CoreWebView2.SourceChanged += (_, _) =>
        {
            if (_window is not null && Uri.TryCreate(_web?.CoreWebView2?.Source, UriKind.Absolute, out var u)) _window.Heading = u.Host;
        };
        _web.CoreWebView2.NavigationCompleted += (_, e) => _offline = !e.IsSuccess && e.WebErrorStatus is
            CoreWebView2WebErrorStatus.CannotConnect or CoreWebView2WebErrorStatus.HostNameNotResolved
            or CoreWebView2WebErrorStatus.ServerUnreachable or CoreWebView2WebErrorStatus.Disconnected
            or CoreWebView2WebErrorStatus.Timeout;
        _web.CoreWebView2.Navigate(settings.Address);
    }

    /// Only ever type into or read the Copilot site itself, never a sign-in page.
    private bool OnCopilot() =>
        Uri.TryCreate(Web.Source, UriKind.Absolute, out var now) && now.Host == new Uri(settings.Address).Host;

    private CoreWebView2 Web => _window is null || _web?.CoreWebView2 is null
        ? throw new BriefException("The Copilot window was closed.") : _web.CoreWebView2;

    private async Task<bool> ReadyAsync() =>
        _offline ? throw new BriefException("Copilot couldn't be reached.") : OnCopilot() && await Script("window.__courier?.ready()") == "true";

    private async Task AskAsync()
    {
        await Task.Delay(1500); // the page can redraw its message box just after it appears
        for (var attempt = 0; attempt < 3; attempt++)
        {
            if (!OnCopilot()) break;
            await Script("window.__courier.focus()");
            if (await Script("window.__courier.typed()") is "\"\"" or "null" || attempt == 0)
                await Web.CallDevToolsProtocolMethodAsync("Input.insertText", JsonSerializer.Serialize(new { text = Flat(settings.Prompt) }));
            await Task.Delay(700);
            var typed = JsonSerializer.Deserialize<string>(await Script("window.__courier.typed()")) ?? "";
            if (!typed.Contains(Flat(settings.Prompt))) continue;
            foreach (var type in new[] { "keyDown", "keyUp" })
                await Web.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent", JsonSerializer.Serialize(new
                {
                    type, key = "Enter", code = "Enter", windowsVirtualKeyCode = 13, text = type == "keyDown" ? "\r" : ""
                }));
            return;
        }
        throw new BriefException("Couldn't send your request to Copilot.");
    }

    private async Task<string> ReadAnswerAsync()
    {
        var (last, settled) = ("", 0);
        var arg = JsonSerializer.Serialize(Flat(settings.Prompt));
        var done = await WaitUntil(async () =>
        {
            if (!OnCopilot()) return false;
            var json = await Script($"window.__courier?.answer({arg})");
            if (json is "null" or "") return false;
            using var doc = JsonDocument.Parse(json);
            var text = doc.RootElement.GetProperty("text").GetString() ?? "";
            settled = !doc.RootElement.GetProperty("busy").GetBoolean() && text == last ? settled + 1 : 0;
            last = text;
            return settled >= SettledPolls && text.Length >= MinLength;
        }, AnswerWait);
        return done ? last : throw new BriefException("Copilot didn't finish a brief.");
    }

    private Task<string> Script(string js) => Web.ExecuteScriptAsync(js);
    private static string Flat(string s) => string.Join(' ', s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    private static async Task<bool> WaitUntil(Func<Task<bool>> check, TimeSpan limit)
    {
        for (var end = DateTime.UtcNow + limit; DateTime.UtcNow < end; await Task.Delay(1500))
            if (await check()) return true;
        return false;
    }

    private void Close()
    {
        _web?.Dispose();
        _window?.Close();
        (_web, _window) = (null, null);
    }
}
