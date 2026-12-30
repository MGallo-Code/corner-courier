using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace CornerCourier;

/// Turns a brief (Markdown-like text) into the newsletter page. Every line of the brief is kept.
public static class Brief
{
    private record Section(string Heading, List<string> Lines);

    public static string Title(string text) =>
        Lines(text).Where(l => l.StartsWith('#')).Select(l => Plain(l.TrimStart('#'))).FirstOrDefault() ?? "Your brief";

    /// For the bubble: how many numbered items sit under each priority (only levels with any).
    public static IReadOnlyList<(int Count, string Level)> Counts(string text)
    {
        var (_, _, sections) = Split(text);
        return (from level in new[] { "red", "yellow", "green" }
                let n = sections.Where(s => Level(s.Heading) == level)
                                .Sum(s => s.Lines.Count(l => IsItem(Plain(l.TrimStart('#')))))
                where n > 0
                select (n, level)).ToList();
    }

    public static string ToHtml(string text)
    {
        var (title, intro, sections) = Split(text);
        var notes = new List<string>();
        foreach (var lines in sections.Select(s => s.Lines).Prepend(intro))
        {
            notes.AddRange(lines.Where(IsNote));
            lines.RemoveAll(IsNote);
        }
        // The overview table reads best first.
        var ordered = sections.OrderBy(s => s.Heading.Contains("bottom line", StringComparison.OrdinalIgnoreCase) ? 0 : 1);

        var html = new StringBuilder($"<header><h1>{Inline(title)}</h1>");
        foreach (var l in intro) html.Append($"<p class=meta>{Inline(l)}</p>");
        html.Append("</header>");
        foreach (var n in notes) html.Append($"<p class=note>{Inline(n)}</p>");
        foreach (var s in ordered)
        {
            html.Append("<section>");
            if (s.Heading != "") html.Append($"<h2 class=\"{Level(s.Heading)}\">{Inline(s.Heading)}</h2>");
            AppendBody(html, s.Lines);
            html.Append("</section>");
        }
        return Page(html.ToString());
    }

    public static string Page(string body) =>
        "<!doctype html><meta charset=utf-8>" +
        "<meta http-equiv=Content-Security-Policy content=\"default-src 'none'; style-src 'unsafe-inline'\">" +
        $"<style>{App.Resource("newsletter.css")}</style><main>{body}</main>";

    private static (string, List<string>, List<Section>) Split(string text)
    {
        string? title = null;
        var intro = new List<string>();
        var sections = new List<Section>();
        foreach (var line in Lines(text))
        {
            var heading = line.StartsWith('#') ? line.TrimStart('#').Trim() : null;
            if (heading is not null && title is null) title = heading;
            else if (heading is not null && !IsItem(Plain(heading))) sections.Add(new(heading, []));
            else if (sections.Count > 0) sections[^1].Lines.Add(line);
            else if (heading is null && line[0] is not ('-' or '*' or '|') && !IsItem(line) || IsBold(line)) intro.Add(line);
            else sections.Add(new("", [line]));
        }
        return (title ?? "Your brief", intro, sections);
    }

    private static void AppendBody(StringBuilder html, List<string> lines)
    {
        string open = "";
        void Switch(string tag)
        {
            if (open == tag) return;
            if (open != "") html.Append($"</{open}>");
            if (tag != "") html.Append($"<{tag}>");
            open = tag;
        }
        foreach (var line in lines)
        {
            var bare = line.TrimStart('#').Trim();
            if (line.StartsWith('|'))
            {
                if (Regex.IsMatch(line, @"^[|\s:-]+$")) continue;
                var cell = open == "table" ? "td" : "th";
                Switch("table");
                html.Append("<tr>");
                foreach (var c in line.Trim('|').Split('|')) html.Append($"<{cell}>{Inline(c.Trim())}</{cell}>");
                html.Append("</tr>");
            }
            else if (Regex.IsMatch(line, @"^[-*•]\s"))
            {
                Switch("ul");
                html.Append($"<li>{Inline(line[1..].Trim())}</li>");
            }
            else
            {
                Switch("");
                var tag = IsItem(Plain(bare)) ? "h3" : "p";
                html.Append($"<{tag}>{Inline(bare)}</{tag}>");
            }
        }
        Switch("");
    }

    private static IEnumerable<string> Lines(string text) =>
        text.Split('\n').Select(l => l.Trim()).Where(l => l != "" && !Regex.IsMatch(l, @"^([-*_])\1{2,}$"));

    private static string Plain(string s) => s.Replace("**", "").Trim();
    private static bool IsBold(string s) => s.StartsWith("**");
    private static bool IsItem(string s) => Regex.IsMatch(s, @"^\d+[.)]\s");
    private static bool IsNote(string s) => Regex.IsMatch(Plain(s), @"^note:", RegexOptions.IgnoreCase);

    private static string Level(string heading) =>
        heading.Contains("🔴") || Regex.IsMatch(heading, @"\bred\b", RegexOptions.IgnoreCase) ? "red" :
        heading.Contains("🟡") || Regex.IsMatch(heading, @"\byellow\b", RegexOptions.IgnoreCase) ? "yellow" :
        heading.Contains("🟢") || Regex.IsMatch(heading, @"\bgreen\b", RegexOptions.IgnoreCase) ? "green" : "";

    /// Escapes first, so nothing in a brief can become markup except bold and web links.
    private static string Inline(string s)
    {
        s = WebUtility.HtmlEncode(s);
        s = Regex.Replace(s, @"\[([^\]]+)\]\((https?://[^\s)]+)\)", "<a href=\"$2\">$1</a>");
        return Regex.Replace(s, @"\*\*(.+?)\*\*", "<strong>$1</strong>");
    }
}
