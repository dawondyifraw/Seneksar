using System.IO;
using System.Text.Json;

namespace Seneksar;

public sealed class AppSettings
{
    public bool Topmost { get; set; } = true;
    public bool Compact { get; set; }
    public bool TrayHintShown { get; set; }
    public double? FullLeft { get; set; }
    public double? FullTop { get; set; }
    public double? FullWidth { get; set; }
    public double? FullHeight { get; set; }

    // Interface language: "am" (default, full Amharic) or "en".
    public string Language { get; set; } = Loc.Amharic;

    // Reminders
    public bool RemindersEnabled { get; set; } = true;
    public bool MorningEnabled { get; set; } = true;
    public int MorningHour { get; set; } = 6;
    public int MorningMinute { get; set; } = 0;
    public bool EveRemindersEnabled { get; set; } = true;
    public int EveHour { get; set; } = 19;
    public int EveMinute { get; set; } = 0;
    public bool EveIncludeWeekly { get; set; } = true;

    // Delivery markers (yyyy-MM-dd) so each reminder fires at most once a day.
    public string? LastMorningReminderDate { get; set; }
    public string? LastEveReminderDate { get; set; }

    public void Normalize()
    {
        Language = Loc.NormalizeLanguage(Language);
        MorningHour = ((MorningHour % 24) + 24) % 24;
        MorningMinute = Math.Clamp(MorningMinute, 0, 59);
        EveHour = ((EveHour % 24) + 24) % 24;
        EveMinute = Math.Clamp(EveMinute, 0, 59);
    }
}

/// <summary>Loads and saves user preferences in <c>%AppData%\Seneksar\settings.json</c>.</summary>
public static class SettingsStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private static string Folder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Seneksar");

    private static string FilePath => Path.Combine(Folder, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Options);
                if (loaded is not null)
                {
                    loaded.Normalize();
                    return loaded;
                }
            }
        }
        catch
        {
            // Corrupt or unreadable settings fall back to defaults.
        }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(settings, Options));
        }
        catch
        {
            // Preferences are a convenience; never crash the widget over them.
        }
    }
}
