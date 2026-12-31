using System.Globalization;
using System.Text.RegularExpressions;
using Seneksar.Calendar;

namespace Seneksar;

/// <summary>
/// Two-language UI layer: English and full Amharic. Amharic mode presents
/// Orthodox labels, dates and numbers in Amharic / Ethiopic numerals.
/// </summary>
public static class Loc
{
    public const string English = "en";
    public const string Amharic = "am";

    public static string Language { get; private set; } = Amharic;
    public static bool IsAm { get; private set; } = true;

    public static event Action? Changed;

    public static void SetLanguage(string? code, bool notify = true)
    {
        bool am = !string.Equals(code, English, StringComparison.OrdinalIgnoreCase);
        string normalized = am ? Amharic : English;
        bool changed = normalized != Language;
        Language = normalized;
        IsAm = am;
        if (notify && changed) Changed?.Invoke();
    }

    public static string T(string en, string am) => IsAm ? am : en;

    public static string NormalizeLanguage(string? code) =>
        string.Equals(code, English, StringComparison.OrdinalIgnoreCase) ? English : Amharic;

    // ------------------------------------------------------------------
    // Months, weekdays and Gregorian dates in Amharic
    // ------------------------------------------------------------------

    private static readonly string[] GregorianMonthsAm =
    {
        "", "ጃንዩወሪ", "ፌብሩወሪ", "ማርች", "ኤፕሪል", "ሜይ", "ጁን",
        "ጁላይ", "ኦገስት", "ሴፕቴምበር", "ኦክቶበር", "ኖቬምበር", "ዲሴምበር",
    };

    private static readonly string[] GregorianMonthsAmShort =
    {
        "", "ጃንዩ", "ፌብሩ", "ማርች", "ኤፕሪ", "ሜይ", "ጁን",
        "ጁላይ", "ኦገስ", "ሴፕቴ", "ኦክቶ", "ኖቬም", "ዲሴም",
    };

    private static readonly string[] EthiopianMonthsAmShort =
    {
        "", "መስከ", "ጥቅም", "ኅዳር", "ታኅሣ", "ጥር", "የካቲ",
        "መጋቢ", "ሚያዝ", "ግንቦ", "ሰኔ", "ሐምሌ", "ነሐሴ", "ጳጉሜ",
    };

    public static string MonthName(int month) => IsAm
        ? CalendarMath.MonthInfo(month).NameAm
        : CalendarMath.MonthInfo(month).NameEn;

    public static string MonthNameOther(int month) => IsAm
        ? CalendarMath.MonthInfo(month).NameEn
        : CalendarMath.MonthInfo(month).NameAm;

    public static string MonthChipLabel(int month) => IsAm
        ? EthiopianMonthsAmShort[Math.Clamp(month, 1, 13)]
        : CalendarMath.MonthInfo(month).ShortEn;

    public static string WeekdayName(DayOfWeek day) => CalendarMath.WeekdayInfo(day).NameAm;

    public static string WeekdayNameEn(DayOfWeek day) => CalendarMath.WeekdayInfo(day).NameEn;

    public static string WeekdayTranslit(DayOfWeek day) => CalendarMath.WeekdayInfo(day).NameTranslit;

    public static string Num(int number) => IsAm
        ? CalendarMath.EthiopicNumeral(number)
        : number.ToString(CultureInfo.InvariantCulture);

    public static string YearLabel(int ethiopianYear) => IsAm
        ? $"{CalendarMath.EthiopicNumeral(ethiopianYear)} ዓ.ም."
        : $"{ethiopianYear} E.C.";

    public static string GregorianShort(DateOnly date) => IsAm
        ? $"{GregorianMonthsAmShort[date.Month]} {CalendarMath.EthiopicNumeral(date.Day)}"
        : CalendarMath.FormatGregorianShort(date);

    public static string GregorianShortWithYear(DateOnly date) => IsAm
        ? $"{GregorianMonthsAmShort[date.Month]} {CalendarMath.EthiopicNumeral(date.Day)}፣ {CalendarMath.EthiopicNumeral(date.Year)} እ.ኤ.አ."
        : $"{CalendarMath.FormatGregorianShort(date)}, {date.Year}";

    public static string GregorianLong(DateOnly date) => IsAm
        ? $"{WeekdayName(date.DayOfWeek)}፣ {GregorianMonthsAm[date.Month]} {CalendarMath.EthiopicNumeral(date.Day)} ቀን {CalendarMath.EthiopicNumeral(date.Year)} እ.ኤ.አ."
        : CalendarMath.FormatGregorianLong(date);

    public static string GregorianMonthShortAm(int month) => GregorianMonthsAmShort[Math.Clamp(month, 1, 12)];

    public static string GregorianRange(DateOnly start, DateOnly end)
    {
        if (!IsAm)
        {
            string s = CalendarMath.FormatGregorianShort(start);
            string e = CalendarMath.FormatGregorianShort(end);
            return start.Year == end.Year
                ? $"{s} – {e}, {end.Year}"
                : $"{s}, {start.Year} – {e}, {end.Year}";
        }

        string sa = $"{GregorianMonthsAm[start.Month]} {CalendarMath.EthiopicNumeral(start.Day)}";
        string ea = $"{GregorianMonthsAm[end.Month]} {CalendarMath.EthiopicNumeral(end.Day)}";
        return start.Year == end.Year
            ? $"{sa} – {ea}፣ {CalendarMath.EthiopicNumeral(end.Year)} እ.ኤ.አ."
            : $"{sa}፣ {CalendarMath.EthiopicNumeral(start.Year)} – {ea}፣ {CalendarMath.EthiopicNumeral(end.Year)} እ.ኤ.አ.";
    }

    public static string EthiopianDateCompact(EthiopianDate eth) => IsAm
        ? $"{EthiopianMonthsAmShort[Math.Clamp(eth.Month, 1, 13)]} {CalendarMath.EthiopicNumeral(eth.Day)}"
        : $"{CalendarMath.MonthInfo(eth.Month).ShortEn} {eth.Day}";

    public static string EthiopicCompact(EthiopianDate eth) => IsAm
        ? $"{EthiopianMonthsAmShort[Math.Clamp(eth.Month, 1, 13)]} {CalendarMath.EthiopicNumeral(eth.Day)}"
        : $"{CalendarMath.MonthInfo(eth.Month).ShortEn} {eth.Day}";

    public static string EthiopianDateLong(EthiopianDate eth) => IsAm
        ? $"{CalendarMath.MonthInfo(eth.Month).NameAm} {CalendarMath.EthiopicNumeral(eth.Day)} ቀን {CalendarMath.EthiopicNumeral(eth.Year)} ዓ.ም."
        : $"{CalendarMath.MonthInfo(eth.Month).NameEn} {eth.Day}, {eth.Year} E.C.";

    public static string EthiopianDateShort(EthiopianDate eth) => IsAm
        ? $"{CalendarMath.MonthInfo(eth.Month).NameAm} {CalendarMath.EthiopicNumeral(eth.Day)}"
        : $"{CalendarMath.MonthInfo(eth.Month).NameEn} {eth.Day}";

    /// <summary>Label for a minute value inside a time picker (0 is shown as "o'clock").</summary>
    public static string MinuteLabel(int minute) => IsAm
        ? (minute == 0 ? "ሙሉ" : CalendarMath.EthiopicNumeral(minute))
        : minute.ToString("00", CultureInfo.InvariantCulture);

    public static string Time12(int hour, int minute)
    {
        hour = ((hour % 24) + 24) % 24;
        int h12 = hour % 12;
        if (h12 == 0) h12 = 12;
        string mm = minute.ToString("00", CultureInfo.InvariantCulture);
        if (!IsAm)
        {
            string ampm = hour < 12 ? "AM" : "PM";
            return $"{h12}:{mm} {ampm}";
        }
        string part = hour switch
        {
            < 6 => "ሌሊት",
            < 12 => "ጠዋት",
            < 18 => "ከሰዓት",
            _ => "ምሽት",
        };
        string hText = CalendarMath.EthiopicNumeral(h12);
        if (minute == 0) return $"{part} {hText} ሰዓት";
        return $"{part} {hText}፡{CalendarMath.EthiopicNumeral(minute)}";
    }

    // ------------------------------------------------------------------
    // Orthodox labels
    // ------------------------------------------------------------------

    public static string RankShort(FeastRank rank)
    {
        if (!IsAm) return rank switch
        {
            FeastRank.Major => "FEAST",
            FeastRank.National => "NATION",
            FeastRank.Marian => "MARIAN",
            FeastRank.Minor => "LORD",
            _ => "SAINT",
        };
        return rank switch
        {
            FeastRank.Major => "ዓብይ",
            FeastRank.National => "ብሔራዊ",
            FeastRank.Marian => "ማርያም",
            FeastRank.Minor => "የጌታ",
            _ => "ቅዱስ",
        };
    }

    public static string RankLabel(FeastRank rank)
    {
        if (!IsAm) return rank switch
        {
            FeastRank.Major => "Major feast",
            FeastRank.Minor => "Feast of the Lord",
            FeastRank.Marian => "Marian feast",
            FeastRank.Saint => "Saint's feast",
            FeastRank.National => "National observance",
            _ => "Feast",
        };
        return rank switch
        {
            FeastRank.Major => "ዓብይ በዓል",
            FeastRank.Minor => "የጌታ በዓል",
            FeastRank.Marian => "የማርያም በዓል",
            FeastRank.Saint => "የቅዱስ በዓል",
            FeastRank.National => "ብሔራዊ በዓል",
            _ => "በዓል",
        };
    }

    public static string RankLabelUpper(FeastRank rank) => IsAm
        ? RankLabel(rank)
        : RankLabel(rank).ToUpperInvariant();

    public static string HeroRankLabel(FeastRank rank)
    {
        if (!IsAm) return rank switch
        {
            FeastRank.Major => "MAJOR FEAST",
            FeastRank.National => "NATIONAL DAY",
            FeastRank.Marian => "MARIAN FEAST",
            FeastRank.Minor => "FEAST OF THE LORD",
            _ => "SAINT'S FEAST",
        };
        return rank switch
        {
            FeastRank.Major => "ዓብይ በዓል",
            FeastRank.National => "ብሔራዊ በዓል",
            FeastRank.Marian => "የማርያም በዓል",
            FeastRank.Minor => "የጌታ በዓል",
            _ => "የቅዱስ በዓል",
        };
    }

    public static string FastSeasonShort(string id, bool isWeekly, bool isVoluntary, string nameAm, string nameEn)
    {
        if (isWeekly) return IsAm ? "ጾመ ድኅነት" : "Weekly fast";
        if (isVoluntary) return IsAm ? "ጾመ ጽጌ" : "Tsome Tsige";
        if (IsAm)
        {
            return id switch
            {
                "abiy" => "ዓቢይ ጾም",
                "nineveh" => "ጾመ ነነዌ",
                "hawaryat" => "ጾመ ሐዋርያት",
                "filseta" => "ጾመ ፍልሰታ",
                "nebiyat" => "ጾመ ነቢያት",
                "gahad-timket" => "ገሀድ ጥምቀት",
                _ => nameAm,
            };
        }
        return id switch
        {
            "abiy" => "Great Lent",
            "nineveh" => "Fast of Nineveh",
            "hawaryat" => "Apostles' Fast",
            "filseta" => "Filseta Fast",
            "nebiyat" => "Tsome Nebiyat",
            "gahad-timket" => "Gahad (Ketera)",
            _ => nameEn,
        };
    }

    public static string FastName(FastStatus fast) => IsAm ? fast.NameAm : fast.NameEn;

    public static string FastDescription(FastStatus fast) =>
        IsAm && fast.DescriptionAm.Length > 0 ? fast.DescriptionAm : fast.Description;

    public static string FeastName(FeastOccurrence feast) => IsAm ? feast.NameAm : feast.NameEn;

    public static string FeastDescription(FeastOccurrence feast) =>
        IsAm && feast.DescriptionAm.Length > 0 ? feast.DescriptionAm : feast.Description;

    private static readonly Regex Parenthetical = new(@"\s*\([^)]*\)", RegexOptions.Compiled);

    public static string FeastShort(FeastOccurrence feast)
    {
        if (!IsAm) return feast.ShortEn;
        string shortName = Parenthetical.Replace(feast.NameAm, "").Trim();
        return shortName.Length > 0 ? shortName : feast.NameAm;
    }

    public static string FastBadge(bool weekly, bool voluntary, bool paschal)
    {
        if (weekly) return IsAm ? "ጾም" : "FAST";
        if (voluntary) return IsAm ? "ጾም" : "FAST";
        if (paschal) return "";
        return IsAm ? "ጾም" : "FAST";
    }

    public static string FastCardBadge(bool weekly, bool voluntary) => IsAm
        ? (weekly ? "የሳምንት ጾም" : voluntary ? "በፈቃድ ጾም" : "የተጠበቀ ጾም")
        : (weekly ? "WEEKLY FAST" : voluntary ? "VOLUNTARY FAST" : "REQUIRED FAST");

    public static string DaysLeft(int remaining)
    {
        if (!IsAm)
            return remaining == 0 ? "Last day" : $"{remaining} day{(remaining == 1 ? "" : "s")} left";
        if (remaining == 0) return "የመጨረሻ ቀን";
        return remaining == 1
            ? "፩ ቀን ቀርቷል"
            : $"{CalendarMath.EthiopicNumeral(remaining)} ቀናት ቀርተዋል";
    }

    public static string RelativeDay(DateOnly date, DateOnly today)
    {
        int diff = date.DayNumber - today.DayNumber;
        if (!IsAm)
        {
            if (diff <= 0) return "Today";
            if (diff == 1) return "Tomorrow";
            return $"in {diff} days";
        }
        if (diff <= 0) return "ዛሬ";
        if (diff == 1) return "ነገ";
        return $"ከ{CalendarMath.EthiopicNumeral(diff)} ቀናት በኋላ";
    }

    public static string FeastKindLabel(bool movable) => IsAm
        ? (movable ? "ተንቀሳቃሽ · በባሕረ ሐሳብ" : "ቋሚ በዓል")
        : (movable ? "Movable · Bahire Hasab" : "Fixed feast");

    public static string CommemorationCount(int count) => IsAm
        ? (count == 1 ? "፩ ማስታወሻ" : $"{CalendarMath.EthiopicNumeral(count)} ማስታወሻዎች")
        : $"{count} commemoration{(count == 1 ? "" : "s")}";

    public static string ResultCount(int count) => IsAm
        ? (count == 1 ? "፩ ውጤት" : $"{CalendarMath.EthiopicNumeral(count)} ውጤቶች")
        : $"{count} result{(count == 1 ? "" : "s")}";

    public static string Evangelist(YearContext ctx) => IsAm
        ? ctx.EvangelistAm
        : $"{ctx.EvangelistEn} · {ctx.EvangelistAm}";

    public static string AmeteAlem(int ameteAlem) => IsAm
        ? $"ዓመተ ዓለም {CalendarMath.EthiopicNumeral(ameteAlem)}"
        : $"Amete Alem {ameteAlem}";

    public static string SynaxariumTitle(SynaxariumEntry entry)
    {
        if (!IsAm) return entry.TitleEn;
        return entry.TitleAm.Length > 0 ? entry.TitleAm : entry.TitleEn;
    }
}
