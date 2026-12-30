using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace CornerCourier;

public partial class NewsletterWindow : ChromeWindow
{
    public record Row(string Path, string Day, string Time);
    private readonly App _app;
    private bool _ready;

    public NewsletterWindow(App app)
    {
        InitializeComponent();
        _app = app;
        _app.BusyChanged += ShowBusy;
        Closed += (_, _) => { _app.BusyChanged -= ShowBusy; Web.Dispose(); };
        ShowBusy();
        Loaded += async (_, _) =>
        {
            await Web.EnsureCoreWebView2Async(await App.Browser());
            var s = Web.CoreWebView2.Settings;
            (s.IsScriptEnabled, s.AreDevToolsEnabled, s.IsStatusBarEnabled) = (false, false, false);
            Web.CoreWebView2.Profile.PreferredColorScheme = CoreWebView2PreferredColorScheme.Light;
            Web.CoreWebView2.NavigationStarting += (_, e) =>
            {
                if (e.Uri.StartsWith("data:") || e.Uri == "about:blank") return;
                e.Cancel = true;
                if (e.IsUserInitiated) OpenLink(e.Uri);
            };
            Web.CoreWebView2.NewWindowRequested += (_, e) => { e.Handled = true; if (e.IsUserInitiated) OpenLink(e.Uri); };
            _ready = true;
            Reload();
        };
    }

    /// Lists every brief and shows the newest.
    public void Reload()
    {
        var us = CultureInfo.GetCultureInfo("en-US");
        Past.ItemsSource = Store.All().Select(p => (p, d: Store.When(p)))
            .Select(x => new Row(x.p, x.d.ToString("ddd, MMM d", us), x.d.ToString("h:mm tt", us))).ToList();
        Past.SelectedIndex = 0;
        if (Past.Items.Count == 0 && _ready) Web.NavigateToString(Brief.Page("<p class=empty>No briefs yet</p>"));
    }

    private void Past_Changed(object s, RoutedEventArgs e)
    {
        if (!_ready || Past.SelectedItem is not Row row) return;
        var text = File.ReadAllText(row.Path);
        Title = Brief.Title(text);
        Web.NavigateToString(Brief.ToHtml(text));
    }

    private void ShowBusy() => (Get.IsEnabled, Get.Content) = (!_app.Busy, _app.Busy ? "Getting brief…" : "Get brief now");
    private void Get_Click(object s, RoutedEventArgs e) => _ = _app.GetBrief();

    private static void OpenLink(string uri)
    {
        if (Uri.TryCreate(uri, UriKind.Absolute, out var u) && u.Scheme is "http" or "https")
            Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true });
    }
}
