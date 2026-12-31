using System.Globalization;
using Seneksar.Calendar;

namespace Seneksar;

public sealed record ReminderMessage(string Kind, string Title, IReadOnlyList<string> Lines, DateOnly TargetDate);

/// <summary>
/// Builds and schedules the daily morning summary and the evening "tomorrow"
/// reminder. Everything is computed locally from the calendar engine.
/// </summary>
public static class ReminderPlanner
{
    public static readonly TimeSpan DeliveryWindow = TimeSpan.FromHours(4);

    public static string Iso(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static DateOnly? ParseIso(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        return DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    /// <summary>True when a reminder scheduled for today at hour:minute should fire now.</summary>
    public static bool IsDue(int hour, int minute, DateTime now, string? lastHandledDate)
    {
        var today = DateOnly.FromDateTime(now);
        if (string.Equals(lastHandledDate, Iso(today), StringComparison.Ordinal)) return false;
        var scheduled = now.Date.AddHours(hour).AddMinutes(minute);
        return now >= scheduled && now < scheduled + DeliveryWindow;
    }

    public static ReminderMessage BuildMorning(DateOnly date, EcclesiasticalCalendar cal, SynaxariumStore syn)
    {
        var info = cal.GetDayInfo(date);
        var eth = info.Ethiopian;
        bool am = Loc.IsAm;
        string title = Loc.T("Today in the Church", "የዛሬ ማስታወሻ");
        var lines = new List<string>();

        lines.Add(am
            ? $"{Loc.WeekdayName(date.DayOfWeek)}፣ {Loc.EthiopianDateLong(eth)}"
            : $"{CalendarMath.WeekdayInfo(date.DayOfWeek).NameEn}, {Loc.EthiopianDateLong(eth)}");
        lines.Add(Loc.GregorianLong(date));

        if (info.Feasts.Count > 0)
        {
            string names = string.Join("  ·  ", info.Feasts.Select(Loc.FeastName));
            lines.Add(am ? $"በዓል፦ {names}" : $"Feast: {names}");
        }

        if (info.Fast is { } fast)
        {
            string progress = fast.HasProgress && !fast.IsWeekly
                ? (am ? $" — ቀን {Loc.Num(fast.DayNumber)} ከ{Loc.Num(fast.TotalDays)}" : $" — day {fast.DayNumber} of {fast.TotalDays}")
                : "";
            string label = fast.Observance == FastObservance.Voluntary
                ? (am ? "በፈቃድ ጾም፦ " : "Voluntary fast: ")
                : (am ? "ጾም፦ " : "Fast: ");
            lines.Add(label + Loc.FastName(fast) + progress);
        }
        else if (info.IsPaschalSeason)
        {
            lines.Add(am
                ? $"የትንሣኤ ወቅት — ቀን {Loc.Num(info.PaschalDay)} ከ፶ · ጾም የለም"
                : $"Paschal season — day {info.PaschalDay} of 50 · no fasting");
        }
        else
        {
            lines.Add(Loc.T("Not a fasting day", "ዛሬ የጾም ቀን አይደለም"));
        }

        if (info.Monthly.Count > 0)
        {
            string names = string.Join("  ·  ", info.Monthly.Select(m => am ? m.NameAm : m.NameEn));
            lines.Add(am ? $"ወርሃዊ በዓል፦ {names}" : $"Monthly: {names}");
        }

        var synEntries = syn.Get(eth.Month, eth.Day);
        if (synEntries.Count > 0)
        {
            string first = Loc.SynaxariumTitle(synEntries[0]);
            string prefix = am ? $"ስንክሳር ({Loc.Num(synEntries.Count)})፦ " : $"Synaxarium ({synEntries.Count}): ";
            lines.Add(prefix + first);
        }

        return new ReminderMessage("morning", title, lines, date);
    }

    public static ReminderMessage? BuildEve(DateOnly today, EcclesiasticalCalendar cal, SynaxariumStore syn, bool includeWeekly)
    {
        var tomorrow = today.AddDays(1);
        var info = cal.GetDayInfo(tomorrow);
        var todayInfo = cal.GetDayInfo(today);
        bool am = Loc.IsAm;
        var lines = new List<string>();
        bool hasEvent = false;

        string title = Loc.T("Tomorrow in the Church", "የነገ ማስታወሻ");
        lines.Add(am
            ? $"{Loc.WeekdayName(tomorrow.DayOfWeek)}፣ {Loc.EthiopianDateLong(info.Ethiopian)}"
            : $"{CalendarMath.WeekdayInfo(tomorrow.DayOfWeek).NameEn}, {Loc.EthiopianDateLong(info.Ethiopian)}");
        lines.Add(Loc.GregorianLong(tomorrow));

        if (info.Feasts.Count > 0)
        {
            hasEvent = true;
            string names = string.Join("  ·  ", info.Feasts.Select(Loc.FeastName));
            lines.Add(am ? $"ነገ በዓል፦ {names}" : $"Tomorrow's feast: {names}");
        }

        var fast = info.Fast;
        if (fast is { Observance: FastObservance.Required, IsWeekly: false })
        {
            bool continuing = todayInfo.Fast is { Observance: FastObservance.Required, IsWeekly: false } prev && prev.Id == fast.Id;
            if (!continuing)
            {
                hasEvent = true;
                lines.Add(am
                    ? $"ጾም ይጀምራል፦ {fast.NameAm}"
                    : $"A fast begins: {fast.NameEn}");
            }
        }
        else if (includeWeekly && fast is { IsWeekly: true })
        {
            hasEvent = true;
            string day = am ? Loc.WeekdayName(tomorrow.DayOfWeek) : CalendarMath.WeekdayInfo(tomorrow.DayOfWeek).NameEn;
            lines.Add(am ? $"የሳምንት ጾም፦ {day}" : $"Weekly fast: {day}");
        }

        if (!hasEvent) return null;

        if (syn.Get(info.Ethiopian.Month, info.Ethiopian.Day).Count > 0)
        {
            lines.Add(am ? "በነገው ስንክሳርም አለ።" : "Synaxarium commemorations are also read tomorrow.");
        }

        return new ReminderMessage("eve", title, lines, tomorrow);
    }

    public static ReminderMessage BuildTest(DateOnly today, EcclesiasticalCalendar cal, SynaxariumStore syn)
    {
        var morning = BuildMorning(today, cal, syn);
        string title = Loc.T("Test reminder", "የሙከራ ማስታወሻ");
        return morning with { Kind = "test", Title = title };
    }

    public static string DescribeMorningSchedule(int hour, int minute) => Loc.IsAm
        ? $"በየቀኑ በ{Loc.Time12(hour, minute)} የዛሬን በዓል፣ ጾምና ስንክሳር ያሳውቃል።"
        : $"Every day at {Loc.Time12(hour, minute)}, summarises today's feasts, fast and Synaxarium.";

    public static string DescribeEveSchedule(int hour, int minute, bool includeWeekly) => Loc.IsAm
        ? $"በየቀኑ በ{Loc.Time12(hour, minute)} የነገን በዓልና ጾም ያሳውቃል።" +
          (includeWeekly ? " የረቡዕና የዓርብ ጾምም ይካተታል።" : " የሳምንት ጾም አይካተትም።")
        : $"Every day at {Loc.Time12(hour, minute)}, reminds you of tomorrow's feasts and fasts." +
          (includeWeekly ? " Weekly Wednesday and Friday fasts are included." : " Weekly fasts are not included.");
}
