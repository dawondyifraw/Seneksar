using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Seneksar.Calendar;

public sealed record SynaxariumEntry(int Ordinal, string TitleEn, string TitleAm, string TitleGe);

/// <summary>
/// Daily Synaxarium commemoration titles loaded from the embedded
/// <c>synaxarium.json</c> dataset (titles collected from Atrons.et).
/// </summary>
public sealed class SynaxariumStore
{
    private readonly Dictionary<string, Dictionary<int, List<SynaxariumEntry>>> _months = new();

    public static SynaxariumStore Load()
    {
        var store = new SynaxariumStore();
        var assembly = Assembly.GetExecutingAssembly();
        string? resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("synaxarium.json", StringComparison.OrdinalIgnoreCase));
        if (resourceName is null)
            return store;

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
            return store;

        var file = JsonSerializer.Deserialize<SynFile>(stream, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
        });
        if (file?.Months is null)
            return store;

        foreach (var (slug, days) in file.Months)
        {
            var month = new Dictionary<int, List<SynaxariumEntry>>();
            foreach (var (dayText, entries) in days)
            {
                if (!int.TryParse(dayText, out int day)) continue;
                var list = new List<SynaxariumEntry>();
                int fallbackOrdinal = 1;
                foreach (var e in entries)
                {
                    string en = (e.En ?? "").Trim();
                    string am = (e.Am ?? "").Trim();
                    if (en.Length == 0 && am.Length == 0) continue;
                    list.Add(new SynaxariumEntry(e.N > 0 ? e.N : fallbackOrdinal, en, am, (e.Ge ?? "").Trim()));
                    fallbackOrdinal++;
                }
                month[day] = list;
            }
            store._months[slug] = month;
        }
        return store;
    }

    public IReadOnlyList<SynaxariumEntry> Get(int ethiopianMonth, int ethiopianDay)
    {
        string slug = CalendarMath.MonthInfo(ethiopianMonth).Slug;
        if (_months.TryGetValue(slug, out var month) && month.TryGetValue(ethiopianDay, out var list))
            return list;
        return Array.Empty<SynaxariumEntry>();
    }

    public bool HasPage(int ethiopianMonth, int ethiopianDay) => Get(ethiopianMonth, ethiopianDay).Count > 0;

    public static string GetUrl(int ethiopianMonth, int ethiopianDay)
    {
        string slug = CalendarMath.MonthInfo(ethiopianMonth).Slug;
        return $"https://atrons.et/senkessar/{slug}/{ethiopianDay}";
    }

    public static string GetUrl(EthiopianDate date) => GetUrl(date.Month, date.Day);

    private sealed class SynFile
    {
        [JsonPropertyName("months")]
        public Dictionary<string, Dictionary<string, List<SynEntry>>>? Months { get; set; }
    }

    private sealed class SynEntry
    {
        [JsonPropertyName("n")] public int N { get; set; }
        [JsonPropertyName("en")] public string? En { get; set; }
        [JsonPropertyName("am")] public string? Am { get; set; }
        [JsonPropertyName("ge")] public string? Ge { get; set; }
    }
}
