using System.IO;
using System.Text;
using System.Text.Json;

namespace CornerCourier;

public class Settings
{
    public bool SetUp { get; set; }
    public string Prompt { get; set; } = "Give me my morning news brief, sorted into red, yellow and green priority";
    public string Address { get; set; } = "https://m365.cloud.microsoft/chat";
    public TimeSpan Time { get; set; } = new(8, 0, 0);
    public bool WeekdaysOnly { get; set; } = true;
    public bool StartWithWindows { get; set; } = true;
    public string Folder { get; set; } = "";
    public DateTime FolderSeenUtc { get; set; }
    public DateTime LastRunDate { get; set; }
    public double? Left { get; set; }
    public double? Top { get; set; }
}

/// Settings and past briefs, all kept in one folder on this PC.
public static class Store
{
    public static readonly string Dir = Environment.GetEnvironmentVariable("CORNER_COURIER_DATA")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CornerCourier");
    private static readonly string Briefs = Path.Combine(Dir, "briefs");
    private static readonly string SettingsFile = Path.Combine(Dir, "settings.json");

    public static Settings Load()
    {
        Directory.CreateDirectory(Briefs);
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(SettingsFile)) ?? new(); }
        catch (Exception e) when (e is IOException or JsonException) { return new(); }
    }

    public static void Save(Settings s)
    {
        var temp = SettingsFile + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(s, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, SettingsFile, true);
    }

    public static string Add(string text)
    {
        var path = Path.Combine(Briefs, $"{DateTime.Now:yyyy-MM-dd-HHmmss}.md");
        File.WriteAllText(path, text, Encoding.UTF8);
        return path;
    }

    /// Newest first.
    public static List<string> All() => [.. Directory.GetFiles(Briefs, "*.md").OrderDescending()];

    public static DateTime When(string path) =>
        DateTime.TryParseExact(Path.GetFileNameWithoutExtension(path), "yyyy-MM-dd-HHmmss", null, 0, out var d)
            ? d : File.GetLastWriteTime(path);
}
