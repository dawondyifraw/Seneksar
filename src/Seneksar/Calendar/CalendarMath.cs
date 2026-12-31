using System.Text;

namespace Seneksar.Calendar;

/// <summary>An Ethiopian (Amete Mihret) calendar date.</summary>
public readonly record struct EthiopianDate(int Year, int Month, int Day) : IComparable<EthiopianDate>
{
    public bool IsLeapYear => CalendarMath.IsLeapYear(Year);
    public int DaysInMonth => CalendarMath.DaysInMonth(Year, Month);
    public int DayOfYear => (Month - 1) * 30 + Day;
    public int ToJdn() => CalendarMath.EthiopianToJdn(Year, Month, Day);
    public DateOnly ToGregorian() => CalendarMath.JdnToGregorian(ToJdn());
    public DayOfWeek DayOfWeek => ToGregorian().DayOfWeek;
    public static EthiopianDate FromGregorian(DateOnly date) => CalendarMath.JdnToEthiopian(CalendarMath.GregorianToJdn(date));
    public static EthiopianDate FromJdn(int jdn) => CalendarMath.JdnToEthiopian(jdn);

    public int CompareTo(EthiopianDate other) => ToJdn().CompareTo(other.ToJdn());
    public static bool operator <(EthiopianDate a, EthiopianDate b) => a.ToJdn() < b.ToJdn();
    public static bool operator >(EthiopianDate a, EthiopianDate b) => a.ToJdn() > b.ToJdn();
    public static bool operator <=(EthiopianDate a, EthiopianDate b) => a.ToJdn() <= b.ToJdn();
    public static bool operator >=(EthiopianDate a, EthiopianDate b) => a.ToJdn() >= b.ToJdn();
    public override string ToString() => $"{CalendarMath.MonthInfo(Month).NameEn} {Day}, {Year}";
}

public sealed record MonthRecord(int Number, string NameEn, string NameAm, string ShortEn, string Slug, int Days);
public sealed record WeekdayRecord(DayOfWeek Day, string NameEn, string ShortEn, string NameTranslit, string NameAm);

/// <summary>Conversions between the Gregorian, Julian and Ethiopian calendars.</summary>
public static class CalendarMath
{
    private static readonly MonthRecord[] Months =
    {
        new(0, "", "", "", "", 0),
        new(1, "Meskerem", "መስከረም", "Mes", "meskerem", 30),
        new(2, "Tikimt", "ጥቅምት", "Tik", "tekemt", 30),
        new(3, "Hidar", "ኅዳር", "Hid", "hedar", 30),
        new(4, "Tahsas", "ታኅሣሥ", "Tah", "tahsas", 30),
        new(5, "Tir", "ጥር", "Tir", "ter", 30),
        new(6, "Yekatit", "የካቲት", "Yek", "yekatit", 30),
        new(7, "Megabit", "መጋቢት", "Meg", "megabit", 30),
        new(8, "Miyazia", "ሚያዝያ", "Miy", "miyazya", 30),
        new(9, "Ginbot", "ግንቦት", "Gin", "genbot", 30),
        new(10, "Sene", "ሰኔ", "Sen", "sene", 30),
        new(11, "Hamle", "ሐምሌ", "Ham", "hamle", 30),
        new(12, "Nehase", "ነሐሴ", "Neh", "nehase", 30),
        new(13, "Pagume", "ጳጉሜን", "Pag", "pagume", 5),
    };

    // Sunday-first, matching the calendar grids.
    private static readonly WeekdayRecord[] Weekdays =
    {
        new(DayOfWeek.Sunday, "Sunday", "Sun", "Ehud", "እሑድ"),
        new(DayOfWeek.Monday, "Monday", "Mon", "Segno", "ሰኞ"),
        new(DayOfWeek.Tuesday, "Tuesday", "Tue", "Maksegno", "ማክሰኞ"),
        new(DayOfWeek.Wednesday, "Wednesday", "Wed", "Rebu", "ረቡዕ"),
        new(DayOfWeek.Thursday, "Thursday", "Thu", "Hamus", "ሐሙስ"),
        new(DayOfWeek.Friday, "Friday", "Fri", "Arb", "ዓርብ"),
        new(DayOfWeek.Saturday, "Saturday", "Sat", "Kidame", "ቅዳሜ"),
    };

    public static IReadOnlyList<MonthRecord> MonthList => Months;
    public static MonthRecord MonthInfo(int month) => Months[Math.Clamp(month, 1, 13)];
    public static WeekdayRecord WeekdayInfo(DayOfWeek day) => Weekdays[(int)day];
    public static IReadOnlyList<WeekdayRecord> WeekdayList => Weekdays;

    public static bool IsLeapYear(int ethiopianYear) => ethiopianYear % 4 == 3;

    public static int DaysInMonth(int ethiopianYear, int month) =>
        month == 13 ? (IsLeapYear(ethiopianYear) ? 6 : 5) : 30;

    // ---------------------------------------------------------------------
    // Julian Day Number conversions
    // ---------------------------------------------------------------------

    public static int GregorianToJdn(int year, int month, int day)
    {
        int a = (14 - month) / 12;
        int y = year + 4800 - a;
        int m = month + 12 * a - 3;
        return day + (153 * m + 2) / 5 + 365 * y + y / 4 - y / 100 + y / 400 - 32045;
    }

    public static int GregorianToJdn(DateOnly date) => GregorianToJdn(date.Year, date.Month, date.Day);

    public static DateOnly JdnToGregorian(int jdn)
    {
        int a = jdn + 32044;
        int b = (4 * a + 3) / 146097;
        int c = a - (146097 * b) / 4;
        int d = (4 * c + 3) / 1461;
        int e = c - (1461 * d) / 4;
        int m = (5 * e + 2) / 153;
        int day = e - (153 * m + 2) / 5 + 1;
        int month = m + 3 - 12 * (m / 10);
        int year = 100 * b + d - 4800 + m / 10;
        return new DateOnly(year, month, day);
    }

    public static int JulianToJdn(int year, int month, int day)
    {
        int a = (14 - month) / 12;
        int y = year + 4800 - a;
        int m = month + 12 * a - 3;
        return day + (153 * m + 2) / 5 + 365 * y + y / 4 - 32083;
    }

    public static int EthiopianToJdn(int year, int month, int day) =>
        1724221 + 365 * (year - 1) + year / 4 + 30 * (month - 1) + (day - 1);

    public static int EthiopianToJdn(EthiopianDate date) => EthiopianToJdn(date.Year, date.Month, date.Day);

    public static EthiopianDate JdnToEthiopian(int jdn)
    {
        int year = (4 * (jdn - 1724221)) / 1461 + 1;
        while (EthiopianToJdn(year + 1, 1, 1) <= jdn) year++;
        while (EthiopianToJdn(year, 1, 1) > jdn) year--;
        int doy = jdn - EthiopianToJdn(year, 1, 1);
        if (doy >= 360)
            return new EthiopianDate(year, 13, doy - 360 + 1);
        return new EthiopianDate(year, doy / 30 + 1, doy % 30 + 1);
    }

    public static DateOnly EthiopianToGregorian(int year, int month, int day) =>
        JdnToGregorian(EthiopianToJdn(year, month, day));

    // ---------------------------------------------------------------------
    // Ge'ez / Ethiopic numerals
    // ---------------------------------------------------------------------

    private static readonly string[] Ones = { "", "፩", "፪", "፫", "፬", "፭", "፮", "፯", "፰", "፱" };
    private static readonly string[] Tens = { "", "፲", "፳", "፴", "፵", "፶", "፷", "፸", "፹", "፺" };

    /// <summary>Converts a positive integer to Ethiopic (Ge'ez) numerals, e.g. 2019 → ፳፻፲፱.</summary>
    public static string EthiopicNumeral(int number)
    {
        if (number <= 0) return "፩";
        if (number < 100) return TwoDigit(number);
        if (number < 10000)
        {
            // ፻ is a multiplicative unit: 2019 = ፳ (20) × ፻ + ፲፱ (19).
            int hundreds = number / 100;
            int rest = number % 100;
            var sb = new StringBuilder();
            if (hundreds > 1) sb.Append(TwoDigit(hundreds));
            sb.Append('፻');
            if (rest > 0) sb.Append(rest < 10 ? Ones[rest] : TwoDigit(rest));
            return sb.ToString();
        }
        int myriad = number / 10000;
        int rem = number % 10000;
        var result = new StringBuilder();
        if (myriad > 1) result.Append(EthiopicNumeral(myriad));
        result.Append('፼');
        if (rem > 0) result.Append(EthiopicNumeral(rem));
        return result.ToString();
    }

    private static string TwoDigit(int n)
    {
        int t = n / 10, o = n % 10;
        return Tens[t] + Ones[o];
    }

    // ---------------------------------------------------------------------
    // Year metadata
    // ---------------------------------------------------------------------

    public static string EvangelistEnglish(int ethiopianYear) => (ethiopianYear % 4) switch
    {
        0 => "John",
        1 => "Matthew",
        2 => "Mark",
        _ => "Luke",
    };

    public static string EvangelistAmharic(int ethiopianYear) => (ethiopianYear % 4) switch
    {
        0 => "ዮሐንስ",
        1 => "ማቴዎስ",
        2 => "ማርቆስ",
        _ => "ሉቃስ",
    };

    public static string EvangelistSymbol(int ethiopianYear) => (ethiopianYear % 4) switch
    {
        0 => "eagle",
        1 => "man",
        2 => "lion",
        _ => "ox",
    };

    public static string GregorianMonthShort(int month) => month switch
    {
        1 => "Jan", 2 => "Feb", 3 => "Mar", 4 => "Apr", 5 => "May", 6 => "Jun",
        7 => "Jul", 8 => "Aug", 9 => "Sep", 10 => "Oct", 11 => "Nov", _ => "Dec",
    };

    public static string GregorianMonthLong(int month) => month switch
    {
        1 => "January", 2 => "February", 3 => "March", 4 => "April", 5 => "May", 6 => "June",
        7 => "July", 8 => "August", 9 => "September", 10 => "October", 11 => "November", _ => "December",
    };

    public static string FormatGregorianShort(DateOnly date) =>
        $"{GregorianMonthShort(date.Month)} {date.Day}";

    public static string FormatGregorianLong(DateOnly date) =>
        $"{WeekdayInfo(date.DayOfWeek).NameEn}, {GregorianMonthLong(date.Month)} {date.Day}, {date.Year}";
}
