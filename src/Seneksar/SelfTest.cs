using System.Text;
using Seneksar.Calendar;

namespace Seneksar;

/// <summary>Headless verification of the calendar engine (run with <c>Seneksar.exe --selftest</c>).</summary>
public static class SelfTest
{
    public static int Run()
    {
        int passed = 0, failed = 0;
        var log = new StringBuilder();
        var cal = new EcclesiasticalCalendar();

        void Check(string name, bool condition, string? detail = null)
        {
            if (condition)
            {
                passed++;
            }
            else
            {
                failed++;
                log.AppendLine($"FAIL: {name}" + (detail is null ? "" : $" -> {detail}"));
            }
        }

        void Eq<T>(string name, T actual, T expected)
            => Check(name, EqualityComparer<T>.Default.Equals(actual, expected), $"got {actual}, expected {expected}");

        DateOnly D(int y, int m, int d) => new(y, m, d);

        // ------------------------------------------------------------------
        // Conversions
        // ------------------------------------------------------------------
        Eq("Ethiopian 2016-01-01", CalendarMath.EthiopianToGregorian(2016, 1, 1), D(2023, 9, 12));
        Eq("Ethiopian 2019-01-01", CalendarMath.EthiopianToGregorian(2019, 1, 1), D(2026, 9, 11));
        Eq("Ethiopian 2020-01-01", CalendarMath.EthiopianToGregorian(2020, 1, 1), D(2027, 9, 12));
        Eq("Gregorian 2026-12-28", CalendarMath.JdnToEthiopian(CalendarMath.GregorianToJdn(2026, 12, 28)), new EthiopianDate(2019, 4, 19));
        Eq("Gregorian 2023-09-11 is leap day", CalendarMath.JdnToEthiopian(CalendarMath.GregorianToJdn(2023, 9, 11)), new EthiopianDate(2015, 13, 6));
        Eq("Leap year 2019", CalendarMath.IsLeapYear(2019), true);
        Eq("Leap year 2020", CalendarMath.IsLeapYear(2020), false);
        Eq("Pagume 2019 has 6 days", CalendarMath.DaysInMonth(2019, 13), 6);
        Eq("Pagume 2020 has 5 days", CalendarMath.DaysInMonth(2020, 13), 5);
        Eq("2019 Pagume 6", CalendarMath.EthiopianToGregorian(2019, 13, 6), D(2027, 9, 11));
        for (int y = 2010; y <= 2030; y++)
        {
            foreach (var eth in new[] { new EthiopianDate(y, 1, 1), new EthiopianDate(y, 13, CalendarMath.DaysInMonth(y, 13)), new EthiopianDate(y, 4, 28) })
            {
                var greg = eth.ToGregorian();
                var back = EthiopianDate.FromGregorian(greg);
                if (back != eth)
                {
                    Check($"Round-trip {eth}", false, $"-> {greg} -> {back}");
                }
                else passed++;
            }
        }
        for (int i = 0; i < 800; i++)
        {
            var date = D(2020, 1, 1).AddDays(i);
            var jdn = CalendarMath.GregorianToJdn(date);
            Eq($"JDN round-trip {date:yyyy-MM-dd}", CalendarMath.JdnToGregorian(jdn), date);
        }

        // Ethiopic numerals
        Eq("Numeral 1", CalendarMath.EthiopicNumeral(1), "፩");
        Eq("Numeral 10", CalendarMath.EthiopicNumeral(10), "፲");
        Eq("Numeral 19", CalendarMath.EthiopicNumeral(19), "፲፱");
        Eq("Numeral 100", CalendarMath.EthiopicNumeral(100), "፻");
        Eq("Numeral 2019", CalendarMath.EthiopicNumeral(2019), "፳፻፲፱");

        // ------------------------------------------------------------------
        // Computus
        // ------------------------------------------------------------------
        Eq("Orthodox Easter 2024", EcclesiasticalCalendar.OrthodoxEasterDate(2024), D(2024, 5, 5));
        Eq("Orthodox Easter 2025", EcclesiasticalCalendar.OrthodoxEasterDate(2025), D(2025, 4, 20));
        Eq("Orthodox Easter 2026", EcclesiasticalCalendar.OrthodoxEasterDate(2026), D(2026, 4, 12));
        Eq("Orthodox Easter 2027", EcclesiasticalCalendar.OrthodoxEasterDate(2027), D(2027, 5, 2));
        Eq("Orthodox Easter 2028", EcclesiasticalCalendar.OrthodoxEasterDate(2028), D(2028, 4, 16));

        var c19 = cal.GetYearContext(2019);
        var c20 = cal.GetYearContext(2020);
        var c16 = cal.GetYearContext(2016);
        Eq("2019 Amete Alem", c19.AmeteAlem, 7519);
        Eq("2019 evangelist", c19.EvangelistEn, "Luke");
        Eq("2019 Fasika", CalendarMath.JdnToGregorian(c19.FasikaJdn), D(2027, 5, 2));
        Eq("2019 Lent start", CalendarMath.JdnToGregorian(c19.LentStartJdn), D(2027, 3, 8));
        Eq("2019 Nineveh start", CalendarMath.JdnToGregorian(c19.NinevehStartJdn), D(2027, 2, 22));
        Eq("2019 Debre Zeit", CalendarMath.JdnToGregorian(c19.DebreZeitJdn), D(2027, 4, 4));
        Eq("2019 Hosanna", CalendarMath.JdnToGregorian(c19.HosannaJdn), D(2027, 4, 25));
        Eq("2019 Siklet", CalendarMath.JdnToGregorian(c19.SikletJdn), D(2027, 4, 30));
        Eq("2019 Erget", CalendarMath.JdnToGregorian(c19.ErgetJdn), D(2027, 6, 10));
        Eq("2019 Peraklitos", CalendarMath.JdnToGregorian(c19.PeraklitosJdn), D(2027, 6, 20));
        Eq("2019 Hawaryat start", CalendarMath.JdnToGregorian(c19.HawaryatStartJdn), D(2027, 6, 21));
        Eq("2019 Hawaryat end", CalendarMath.JdnToGregorian(c19.HawaryatEndJdn), D(2027, 7, 11));
        Eq("2020 Fasika", CalendarMath.JdnToGregorian(c20.FasikaJdn), D(2028, 4, 16));
        Eq("2020 Lent start", CalendarMath.JdnToGregorian(c20.LentStartJdn), D(2028, 2, 21));
        Eq("2020 Nineveh start", CalendarMath.JdnToGregorian(c20.NinevehStartJdn), D(2028, 2, 7));
        Eq("2020 Debre Zeit", CalendarMath.JdnToGregorian(c20.DebreZeitJdn), D(2028, 3, 19));
        Eq("2020 Hosanna", CalendarMath.JdnToGregorian(c20.HosannaJdn), D(2028, 4, 9));
        Eq("2020 Siklet", CalendarMath.JdnToGregorian(c20.SikletJdn), D(2028, 4, 14));
        Eq("2020 Peraklitos", CalendarMath.JdnToGregorian(c20.PeraklitosJdn), D(2028, 6, 4));
        Eq("2020 Hawaryat start", CalendarMath.JdnToGregorian(c20.HawaryatStartJdn), D(2028, 6, 5));
        Eq("2016 Fasika", CalendarMath.JdnToGregorian(c16.FasikaJdn), D(2024, 5, 5));

        // ------------------------------------------------------------------
        // 2019 E.C. feasts & fasts
        // ------------------------------------------------------------------
        DayInfo Info(int y, int m, int d) => cal.GetDayInfo(D(y, m, d));
        bool HasFeast(DayInfo info, string id) => info.Feasts.Any(f => f.Id == id);

        var meskel = Info(2026, 9, 27);
        Eq("Meskel date", meskel.Ethiopian, new EthiopianDate(2019, 1, 17));
        Check("Meskel feast", HasFeast(meskel, "meskel"));
        Eq("Enkutatash date", Info(2026, 9, 11).Ethiopian, new EthiopianDate(2019, 1, 1));
        Check("Enkutatash feast", HasFeast(Info(2026, 9, 11), "enkutatash"));

        // Tsome Tsige (voluntary)
        var tsige1 = Info(2026, 10, 6);
        Eq("Tsige start eth", tsige1.Ethiopian, new EthiopianDate(2019, 1, 26));
        Check("Tsige start voluntary", tsige1.Fast is { Id: "tsige", Observance: FastObservance.Voluntary, DayNumber: 1, TotalDays: 40 });
        var tsigeFri = Info(2026, 10, 9);
        Check("Friday in Tsige is weekly required", tsigeFri.Fast is { Id: "dihnet", IsWeekly: true, Observance: FastObservance.Required });
        var tsigeEnd = Info(2026, 11, 14);
        Check("Tsige end day 40", tsigeEnd.Fast is { Id: "tsige", DayNumber: 40, TotalDays: 40 });

        // Tsome Nebiyat
        var neb1 = Info(2026, 11, 24);
        Eq("Nebiyat start eth", neb1.Ethiopian, new EthiopianDate(2019, 3, 15));
        Check("Nebiyat day 1/44", neb1.Fast is { Id: "nebiyat", DayNumber: 1, TotalDays: 44, Observance: FastObservance.Required });
        Check("Sibket on first Sunday", HasFeast(Info(2026, 11, 29), "sibket"));
        Check("Birhan on second Sunday", HasFeast(Info(2026, 12, 6), "birhan"));
        Check("Nolawi on third Sunday", HasFeast(Info(2026, 12, 13), "nolawi"));
        var genna = Info(2027, 1, 7);
        Eq("Genna eth 2019", genna.Ethiopian, new EthiopianDate(2019, 4, 29));
        Check("Genna feast", HasFeast(genna, "genna"));
        Check("Genna is not a fast", genna.Fast is null);
        var gahadGenna = Info(2027, 1, 6);
        Check("Gahad of Genna", gahadGenna.Fast is { Id: "nebiyat", DayNumber: 44, TotalDays: 44, IsStrictEve: true });
        Check("Gahad Genna no weekly override", gahadGenna.Fast?.Observance == FastObservance.Required);
        var timket = Info(2027, 1, 19);
        Eq("Timket eth 2019", timket.Ethiopian, new EthiopianDate(2019, 5, 11));
        Check("Timket feast", HasFeast(timket, "timket"));
        Check("Timket not fast", timket.Fast is null);
        var gahadTimket = Info(2027, 1, 18);
        Check("Gahad of Timket", gahadTimket.Fast is { Id: "gahad-timket", Observance: FastObservance.Required });

        // Nineveh
        for (int i = 0; i < 3; i++)
        {
            var d = Info(2027, 2, 22 + i);
            Check($"Nineveh day {i + 1}", d.Fast is { Id: "nineveh", DayNumber: var dn, TotalDays: 3 } && dn == i + 1);
        }
        Check("After Nineveh is not Nineveh", Info(2027, 2, 25).Fast is not { Id: "nineveh" });

        // Great Lent
        var lent1 = Info(2027, 3, 8);
        Eq("Lent start eth", lent1.Ethiopian, new EthiopianDate(2019, 6, 29));
        Check("Lent day 1/55", lent1.Fast is { Id: "abiy", DayNumber: 1, TotalDays: 55 });
        Check("Mid-Lent Sunday (Fasika-28)", HasFeast(Info(2027, 4, 4), "debre-zeit"));
        Check("Lent day 28 is Debre Zeit", Info(2027, 4, 4).Fast is { Id: "abiy", DayNumber: 28, TotalDays: 55 });
        Check("Hosanna", HasFeast(Info(2027, 4, 25), "hosanna") && Info(2027, 4, 25).Fast is { Id: "abiy", DayNumber: 49 });
        Check("Siklet", HasFeast(Info(2027, 4, 30), "siklet") && Info(2027, 4, 30).Fast is { Id: "abiy", DayNumber: 54 });
        var lentLast = Info(2027, 5, 1);
        Check("Lent day 55/55", lentLast.Fast is { Id: "abiy", DayNumber: 55, TotalDays: 55 });
        var fasika = Info(2027, 5, 2);
        Eq("Fasika eth 2019", fasika.Ethiopian, new EthiopianDate(2019, 8, 24));
        Check("Fasika feast & no fast", HasFeast(fasika, "fasika") && fasika.Fast is null && fasika.IsPaschalSeason && fasika.PaschalDay == 1);
        Check("No Wednesday fast in Pascha", Info(2027, 5, 5).Fast is null);
        Check("No Friday fast in Pascha", Info(2027, 5, 7).Fast is null);
        Check("Rikbe Kahnat", HasFeast(Info(2027, 5, 26), "rikbe-kahnat"));
        Check("Erget", HasFeast(Info(2027, 6, 10), "erget"));
        var pentecost = Info(2027, 6, 20);
        Check("Peraklitos & Paschal day 50", HasFeast(pentecost, "peraklitos") && pentecost.IsPaschalSeason && pentecost.PaschalDay == 50 && pentecost.Fast is null);

        // Apostles' fast
        var haw1 = Info(2027, 6, 21);
        Check("Hawaryat day 1/21", haw1.Fast is { Id: "hawaryat", DayNumber: 1, TotalDays: 21 });
        Check("Wed in Hawaryat", Info(2027, 6, 23).Fast is { Id: "hawaryat", DayNumber: 3, TotalDays: 21 });
        var hawLast = Info(2027, 7, 11);
        Check("Hawaryat day 21/21", hawLast.Fast is { Id: "hawaryat", DayNumber: 21, TotalDays: 21 });
        var peterPaul = Info(2027, 7, 12);
        Check("Sts Peter & Paul", HasFeast(peterPaul, "peter-paul") && peterPaul.Ethiopian == new EthiopianDate(2019, 11, 5) && peterPaul.Fast is null);

        // Filseta
        var fil1 = Info(2027, 8, 7);
        Check("Filseta day 1/15", fil1.Fast is { Id: "filseta", DayNumber: 1, TotalDays: 15 });
        Check("Filseta day 15/15", Info(2027, 8, 21).Fast is { Id: "filseta", DayNumber: 15, TotalDays: 21 - 7 + 1 });
        var filseta = Info(2027, 8, 22);
        Check("Filseta feast", HasFeast(filseta, "filseta") && filseta.Ethiopian == new EthiopianDate(2019, 12, 16));
        Check("Debre Tabor", HasFeast(Info(2027, 8, 19), "debre-tabor") && Info(2027, 8, 19).Ethiopian == new EthiopianDate(2019, 12, 13));

        // ------------------------------------------------------------------
        // 2020 E.C. leap-year shift
        // ------------------------------------------------------------------
        var genna20 = Info(2028, 1, 7);
        Eq("Genna 2020 eth", genna20.Ethiopian, new EthiopianDate(2020, 4, 28));
        Check("Genna 2020 feast", HasFeast(genna20, "genna"));
        var gahad20 = Info(2028, 1, 6);
        Check("Gahad 2020 is Tahsas 27, day 43/43", gahad20.Ethiopian == new EthiopianDate(2020, 4, 27) && gahad20.Fast is { Id: "nebiyat", DayNumber: 43, TotalDays: 43, IsStrictEve: true });
        var timket20 = Info(2028, 1, 20);
        Eq("Timket 2020 eth", timket20.Ethiopian, new EthiopianDate(2020, 5, 11));
        Check("Timket 2020 feast", HasFeast(timket20, "timket"));
        Check("Gahad Timket 2020 (Jan 19)", Info(2028, 1, 19).Fast is { Id: "gahad-timket" });
        Check("Hawaryat 2020 day 1/37", Info(2028, 6, 5).Fast is { Id: "hawaryat", DayNumber: 1, TotalDays: 37 });
        Check("Filseta 2020 start Aug 7", Info(2028, 8, 7).Fast is { Id: "filseta", DayNumber: 1, TotalDays: 15 });
        Eq("2020 Pagume 5 day before new year", CalendarMath.EthiopianToGregorian(2020, 13, 5), D(2028, 9, 10));
        // 2016 (after leap year 2015): Genna on Tahsas 28
        Eq("Genna 2016 eth", Info(2024, 1, 7).Ethiopian, new EthiopianDate(2016, 4, 28));
        Check("Genna 2016 feast", HasFeast(Info(2024, 1, 7), "genna"));
        Check("Nebiyat 2016 Gahad day 43/43", Info(2024, 1, 6).Fast is { Id: "nebiyat", DayNumber: 43, TotalDays: 43, IsStrictEve: true });

        // ------------------------------------------------------------------
        // Monthly commemorations
        // ------------------------------------------------------------------
        var trinity = Info(2026, 9, 17); // Meskerem 7
        Eq("Holy Trinity on day 7", trinity.Ethiopian, new EthiopianDate(2019, 1, 7));
        Check("Monthly Holy Trinity", trinity.Monthly.Any(m => m.Id == "m7"));
        var pagume = Info(2027, 9, 6);
        Eq("Pagume 1 2019", pagume.Ethiopian, new EthiopianDate(2019, 13, 1));
        Check("No monthly commemoration in Pagume", pagume.Monthly.Count == 0);

        // ------------------------------------------------------------------
        // Synaxarium data
        // ------------------------------------------------------------------
        var syn = SynaxariumStore.Load();
        int pageCount = 0, entryCount = 0;
        for (int month = 1; month <= 13; month++)
        {
            int days = month == 13 ? 5 : 30;
            for (int day = 1; day <= days; day++)
            {
                var entries = syn.Get(month, day);
                if (entries.Count > 0)
                {
                    pageCount++;
                    entryCount += entries.Count;
                }
            }
        }
        Eq("Synaxarium pages", pageCount, 365);
        Check("Synaxarium entries > 1000", entryCount > 1000, $"got {entryCount}");
        Eq("Meskerem 1 commemorations", syn.Get(1, 1).Count, 6);
        Check("Pagume 6 has no Atrons page", syn.Get(13, 6).Count == 0);
        Eq("Synaxarium URL", SynaxariumStore.GetUrl(new EthiopianDate(2019, 4, 19)), "https://atrons.et/senkessar/tahsas/19");

        // ------------------------------------------------------------------
        // Upcoming events
        // ------------------------------------------------------------------
        var upcoming = cal.GetUpcomingEvents(D(2026, 12, 28), 40);
        Check("Upcoming has 40 events", upcoming.Count == 40, $"got {upcoming.Count}");
        Check("Upcoming includes Genna", upcoming.Any(e => e.Key == "genna"));
        Check("Upcoming includes Nebiyat", upcoming.Any(e => e.Key == "nebiyat" && e.IsFast));
        Check("Upcoming sorted", upcoming.Zip(upcoming.Skip(1), (a, b) => a.Date <= b.Date).All(x => x));
        var credits = cal.GetFeastsForYear(2019);
        Check("2019 feasts include 2019 Fasika", credits.Any(f => f.Id == "fasika" && f.Date == D(2027, 5, 2)));
        Eq("2019 annual feast count", credits.Count, 30);
        Check("Ordinary day has no annual feast", Info(2026, 12, 30).Feasts.Count == 0);
        Check("Day before Fasika has no annual feast", Info(2027, 5, 1).Feasts.Count == 0);
        Check("Dec 29 2026 has no annual feast", Info(2026, 12, 29).Feasts.Count == 0);
        Check("Only one feast on Fasika", Info(2027, 5, 2).Feasts.Count == 1);
        Check("Only one feast on Meskel", Info(2026, 9, 27).Feasts.Count == 1);
        Check("Kulubi Gabriel on Tahsas 19", Info(2026, 12, 28).Feasts.Any(f => f.Id == "kulubi-gabriel") && Info(2026, 12, 28).Ethiopian == new EthiopianDate(2019, 4, 19));
        Check("No monthly Gabriel on Tahsas 19 (covered by annual feast)", Info(2026, 12, 28).Monthly.Count == 0);
        Check("Hidar Michael", Info(2026, 11, 21).Feasts.Any(f => f.Id == "hidar-michael") && Info(2026, 11, 21).Ethiopian == new EthiopianDate(2019, 3, 12));
        Check("No monthly Michael on Hidar 12 (covered by annual feast)", Info(2026, 11, 21).Monthly.Count == 0);
        Check("Monthly Michael on Tahsas 12", Info(2026, 12, 21).Monthly.Any(m => m.Id == "m12") && Info(2026, 12, 21).Ethiopian == new EthiopianDate(2019, 4, 12));

        // ------------------------------------------------------------------
        // Settings and language normalization
        // ------------------------------------------------------------------
        Eq("NormalizeLanguage EN -> en", Loc.NormalizeLanguage("EN"), Loc.English);
        Eq("NormalizeLanguage am -> am", Loc.NormalizeLanguage("am"), Loc.Amharic);
        Eq("NormalizeLanguage unknown -> am", Loc.NormalizeLanguage("fr"), Loc.Amharic);
        Eq("NormalizeLanguage null -> am", Loc.NormalizeLanguage(null), Loc.Amharic);

        var defaults = new AppSettings();
        Check("Default settings", defaults is
        {
            Language: "am", Topmost: true, Compact: false, RemindersEnabled: true,
            MorningEnabled: true, MorningHour: 6, MorningMinute: 0,
            EveRemindersEnabled: true, EveHour: 19, EveMinute: 0, EveIncludeWeekly: true,
            LastMorningReminderDate: null, LastEveReminderDate: null,
        });

        var bad = new AppSettings { Language = "xx", MorningHour = 25, MorningMinute = 75, EveHour = -1, EveMinute = -5 };
        bad.Normalize();
        Eq("Settings language normalized", bad.Language, Loc.Amharic);
        Eq("Settings morning hour wrapped", bad.MorningHour, 1);
        Eq("Settings morning minute clamped", bad.MorningMinute, 59);
        Eq("Settings eve hour wrapped", bad.EveHour, 23);
        Eq("Settings eve minute clamped", bad.EveMinute, 0);

        int locEvents = 0;
        void OnLocChanged() => locEvents++;
        Loc.Changed += OnLocChanged;
        Loc.SetLanguage("am");
        Eq("Loc event not fired for same language", locEvents, 0);
        Loc.SetLanguage("en");
        Loc.SetLanguage("EN");
        Eq("Loc event fired once per real change", locEvents, 1);
        Loc.SetLanguage("am");
        Eq("Loc event fired switching back", locEvents, 2);
        Loc.Changed -= OnLocChanged;

        // ------------------------------------------------------------------
        // Amharic localization: Ethiopic numerals only, complete labels
        // ------------------------------------------------------------------
        bool HasAsciiDigit(string s) => s.Any(c => c >= '0' && c <= '9');
        bool HasEthiopic(string s) => s.Any(c => c >= '\u1200' && c <= '\u137F');

        Loc.SetLanguage("am");
        Check("Amharic mode active", Loc.IsAm && Loc.Language == Loc.Amharic);

        foreach (var date in new[] { D(2026, 9, 11), D(2026, 12, 29), D(2027, 1, 7), D(2027, 5, 2), D(2027, 9, 11) })
        {
            var eth = EthiopianDate.FromGregorian(date);
            var labels = new (string Name, string Text)[]
            {
                ("GregorianShort", Loc.GregorianShort(date)),
                ("GregorianShortWithYear", Loc.GregorianShortWithYear(date)),
                ("GregorianLong", Loc.GregorianLong(date)),
                ("EthiopianDateLong", Loc.EthiopianDateLong(eth)),
                ("EthiopianDateShort", Loc.EthiopianDateShort(eth)),
                ("EthiopianDateCompact", Loc.EthiopianDateCompact(eth)),
                ("YearLabel", Loc.YearLabel(eth.Year)),
                ("RelativeDay", Loc.RelativeDay(date.AddDays(5), date)),
            };
            foreach (var (name, text) in labels)
                Check($"AM {name} {date:yyyy-MM-dd} has Ethiopic numerals and no Latin digits", !HasAsciiDigit(text) && HasEthiopic(text), text);
        }

        foreach (var (name, text) in new (string, string)[]
        {
            ("GregorianRange", Loc.GregorianRange(D(2026, 12, 10), D(2027, 1, 8))),
            ("GregorianRange cross-year", Loc.GregorianRange(D(2026, 12, 10), D(2028, 1, 8))),
            ("Time12 06:00", Loc.Time12(6, 0)),
            ("Time12 19:05", Loc.Time12(19, 5)),
            ("Time12 00:30", Loc.Time12(0, 30)),
            ("Time12 12:00", Loc.Time12(12, 0)),
            ("MinuteLabel 0", Loc.MinuteLabel(0)),
            ("MinuteLabel 45", Loc.MinuteLabel(45)),
            ("Seconds", Loc.Num(59)),
            ("DaysLeft 0", Loc.DaysLeft(0)),
            ("DaysLeft 1", Loc.DaysLeft(1)),
            ("DaysLeft 8", Loc.DaysLeft(8)),
            ("RelativeDay today", Loc.RelativeDay(D(2026, 12, 29), D(2026, 12, 29))),
            ("RelativeDay tomorrow", Loc.RelativeDay(D(2026, 12, 30), D(2026, 12, 29))),
            ("RelativeDay in 9", Loc.RelativeDay(D(2027, 1, 7), D(2026, 12, 29))),
            ("ResultCount 1", Loc.ResultCount(1)),
            ("ResultCount 3", Loc.ResultCount(3)),
            ("CommemorationCount 1", Loc.CommemorationCount(1)),
            ("CommemorationCount 2", Loc.CommemorationCount(2)),
            ("AmeteAlem", Loc.AmeteAlem(7519)),
            ("DescribeMorningSchedule", ReminderPlanner.DescribeMorningSchedule(6, 0)),
            ("DescribeEveSchedule", ReminderPlanner.DescribeEveSchedule(19, 30, true)),
            ("DescribeEveSchedule no weekly", ReminderPlanner.DescribeEveSchedule(19, 30, false)),
        })
            Check($"AM {name} uses Ethiopic numerals only", !HasAsciiDigit(text) && HasEthiopic(text), text);

        Check("AM Time12 parts", new[] { 0, 5, 11, 12, 15, 19, 23 }.All(h => Loc.Time12(h, 0).Contains("ሰዓት")));
        Check("AM MinuteLabel zero is word", Loc.MinuteLabel(0) == "ሙሉ" && Loc.MinuteLabel(30) == "፴");

        // Every month name, weekday and feast/fast label in Amharic is Ethiopic.
        foreach (var month in Enumerable.Range(1, 13))
        {
            Check($"AM month {month}", HasEthiopic(Loc.MonthName(month)) && HasEthiopic(Loc.MonthChipLabel(month)) && !HasAsciiDigit(Loc.MonthName(month)));
        }
        foreach (DayOfWeek wd in Enum.GetValues<DayOfWeek>())
            Check($"AM weekday {wd}", HasEthiopic(Loc.WeekdayName(wd)) && !HasAsciiDigit(Loc.WeekdayName(wd)));
        foreach (FeastRank rank in Enum.GetValues<FeastRank>())
        {
            foreach (var text in new[] { Loc.RankShort(rank), Loc.RankLabel(rank), Loc.RankLabelUpper(rank), Loc.HeroRankLabel(rank) })
                Check($"AM rank label {rank}", HasEthiopic(text) && !HasAsciiDigit(text), text);
        }

        // Fixed + movable feasts across a whole Ethiopian year have Amharic names and descriptions.
        var yearFeasts = cal.GetFeastsForYear(2019);
        foreach (var feast in yearFeasts)
        {
            var occ = Info(feast.Date.Year, feast.Date.Month, feast.Date.Day).Feasts.FirstOrDefault(f => f.Id == feast.Id);
            if (occ is null)
            {
                Check($"Feast occurrence {feast.Id} resolves on its date", false);
                continue;
            }
            string nAm = Loc.FeastName(occ), dAm = Loc.FeastDescription(occ);
            Check($"AM feast name {feast.Id}", HasEthiopic(nAm) && !HasAsciiDigit(nAm), nAm);
            Check($"AM feast description {feast.Id}", HasEthiopic(dAm) && !HasAsciiDigit(dAm), dAm.Length > 40 ? dAm[..40] : dAm);
            Check($"AM feast short {feast.Id}", HasEthiopic(Loc.FeastShort(occ)) && !HasAsciiDigit(Loc.FeastShort(occ)));
        }

        // Every fast day in 2019 E.C. carries a complete, digit-free Amharic name and description.
        var seenFastLabels = new HashSet<string>();
        for (var day = D(2026, 9, 11); day <= D(2027, 9, 10); day = day.AddDays(1))
        {
            var info = Info(day.Year, day.Month, day.Day);
            if (info.Fast is not { } fast) continue;
            string key = fast.Id + "|" + fast.Observance + "|" + fast.IsStrictEve;
            if (!seenFastLabels.Add(key)) continue;
            string nAm = Loc.FastName(fast), dAm = Loc.FastDescription(fast), card = Loc.FastSeasonShort(fast.Id, fast.IsWeekly, fast.Observance == FastObservance.Voluntary, fast.NameAm, fast.NameEn);
            Check($"AM fast name {key}", HasEthiopic(nAm) && !HasAsciiDigit(nAm), nAm);
            Check($"AM fast description {key}", HasEthiopic(dAm) && !HasAsciiDigit(dAm), dAm);
            Check($"AM fast short {key}", HasEthiopic(card) && !HasAsciiDigit(card), card);
        }
        Check("2019 covers all fast seasons", seenFastLabels.Count >= 7, string.Join(", ", seenFastLabels));

        // Monthly commemorations have Amharic names.
        var seenMonthly = new HashSet<string>();
        for (int day = 1; day <= 30; day++)
        {
            var d = D(2026, 9, 11).AddDays(day - 1); // Meskerem 2019
            var info = Info(d.Year, d.Month, d.Day);
            foreach (var m in info.Monthly)
            {
                if (!seenMonthly.Add(m.Id)) continue;
                Check($"AM monthly name {m.Id}", HasEthiopic(m.NameAm) && !HasAsciiDigit(m.NameAm), m.NameAm);
            }
        }
        Check("Monthly commemorations sample found", seenMonthly.Count >= 15, $"got {seenMonthly.Count}");

        // Synaxarium: every Atrons title has an Amharic rendering without Latin digits.
        int synTotal = 0, synAmOk = 0;
        for (int month = 1; month <= 13; month++)
        {
            int days = CalendarMath.DaysInMonth(2019, month);
            for (int day = 1; day <= days; day++)
            {
                foreach (var entry in syn.Get(month, day))
                {
                    synTotal++;
                    string title = Loc.SynaxariumTitle(entry);
                    if (HasEthiopic(title) && !HasAsciiDigit(title)) synAmOk++;
                }
            }
        }
        Eq("All Synaxarium titles have digit-free Amharic", synAmOk, synTotal);

        foreach (FastStatus synthetic in new[]
        {
            Info(2027, 3, 8).Fast!,            // Great Lent
            Info(2027, 2, 22).Fast!,           // Nineveh
            Info(2027, 6, 21).Fast!,           // Apostles' fast
            Info(2027, 8, 7).Fast!,            // Filseta
            Info(2026, 12, 2).Fast!,           // weekly Wednesday fast
            Info(2026, 10, 6).Fast!,           // Tsome Tsige (voluntary)
            Info(2027, 1, 6).Fast!,            // Gahad of Genna (strict eve)
            Info(2027, 1, 18).Fast!,           // Gahad of Timket
        })
        {
            string desc = Loc.FastDescription(synthetic);
            Check($"AM fast description sample {synthetic.Id}", HasEthiopic(desc) && !HasAsciiDigit(desc), synthetic.Id);
        }

        // English mode sanity for dates, times and counts.
        Loc.SetLanguage("en");
        Eq("EN GregorianShort", Loc.GregorianShort(D(2026, 12, 29)), "Dec 29");
        Eq("EN GregorianLong", Loc.GregorianLong(D(2026, 12, 29)), "Tuesday, December 29, 2026");
        Eq("EN EthiopianDateLong", Loc.EthiopianDateLong(new EthiopianDate(2019, 4, 20)), "Tahsas 20, 2019 E.C.");
        Eq("EN GregorianRange cross-year", Loc.GregorianRange(D(2026, 12, 10), D(2027, 1, 8)), "Dec 10, 2026 – Jan 8, 2027");
        Eq("EN GregorianRange same-year", Loc.GregorianRange(D(2026, 12, 10), D(2026, 12, 25)), "Dec 10 – Dec 25, 2026");
        Eq("EN YearLabel", Loc.YearLabel(2019), "2019 E.C.");
        Eq("EN Num", Loc.Num(2019), "2019");
        Eq("EN Time12 morning", Loc.Time12(6, 0), "6:00 AM");
        Eq("EN Time12 evening", Loc.Time12(19, 5), "7:05 PM");
        Eq("EN Time12 midnight", Loc.Time12(0, 0), "12:00 AM");
        Eq("EN Time12 noon", Loc.Time12(12, 0), "12:00 PM");
        Eq("EN MinuteLabel", Loc.MinuteLabel(0), "00");
        Eq("EN MinuteLabel 45", Loc.MinuteLabel(45), "45");
        Eq("EN DaysLeft 0", Loc.DaysLeft(0), "Last day");
        Eq("EN DaysLeft 1", Loc.DaysLeft(1), "1 day left");
        Eq("EN DaysLeft 8", Loc.DaysLeft(8), "8 days left");
        Eq("EN ResultCount 1", Loc.ResultCount(1), "1 result");
        Eq("EN ResultCount 3", Loc.ResultCount(3), "3 results");
        Eq("EN CommemorationCount 2", Loc.CommemorationCount(2), "2 commemorations");
        Eq("EN DescribeMorningSchedule", ReminderPlanner.DescribeMorningSchedule(6, 0), "Every day at 6:00 AM, summarises today's feasts, fast and Synaxarium.");
        Check("EN DescribeEveSchedule weekly toggles wording",
            ReminderPlanner.DescribeEveSchedule(19, 0, true).Contains("included") &&
            ReminderPlanner.DescribeEveSchedule(19, 0, false).Contains("not included"));
        Eq("EN feast name", Loc.FeastName(Info(2027, 1, 7).Feasts[0]), "Genna (Nativity of Christ)");
        Check("EN synaxarium title is English", syn.Get(4, 20).All(e => Loc.SynaxariumTitle(e) == e.TitleEn));

        // ------------------------------------------------------------------
        // Reminders
        // ------------------------------------------------------------------
        Eq("Iso", ReminderPlanner.Iso(D(2026, 12, 29)), "2026-12-29");
        Eq("ParseIso", ReminderPlanner.ParseIso("2026-12-29"), D(2026, 12, 29));
        Eq("ParseIso invalid", ReminderPlanner.ParseIso("29/12/2026"), null);
        Eq("ParseIso null", ReminderPlanner.ParseIso(null), null);

        var t = new DateTime(2026, 12, 29);
        Check("IsDue before time", !ReminderPlanner.IsDue(6, 0, t.AddHours(5).AddMinutes(59), null));
        Check("IsDue at time", ReminderPlanner.IsDue(6, 0, t.AddHours(6), null));
        Check("IsDue inside the 4h window", ReminderPlanner.IsDue(6, 0, t.AddHours(9).AddMinutes(59), null));
        Check("IsDue after the window", !ReminderPlanner.IsDue(6, 0, t.AddHours(10), null));
        Check("IsDue already handled today", !ReminderPlanner.IsDue(6, 0, t.AddHours(6).AddMinutes(30), "2026-12-29"));
        Check("IsDue handled marker from yesterday", ReminderPlanner.IsDue(6, 0, t.AddDays(1).AddHours(6).AddMinutes(30), "2026-12-29"));
        Check("IsDue evening time", ReminderPlanner.IsDue(19, 30, t.AddHours(20), null) && !ReminderPlanner.IsDue(19, 30, t.AddHours(19), null));

        foreach (var date in new[] { D(2026, 12, 29), D(2027, 1, 7), D(2027, 5, 6), D(2027, 1, 16) })
        {
            Loc.SetLanguage("am");
            var msg = ReminderPlanner.BuildMorning(date, cal, syn);
            string all = msg.Title + "\n" + string.Join("\n", msg.Lines);
            Check($"AM morning {date:yyyy-MM-dd} is Amharic only", HasEthiopic(msg.Title) && !HasAsciiDigit(all), all);
            Eq($"Morning target {date:yyyy-MM-dd}", msg.TargetDate, date);
            Eq($"Morning kind {date:yyyy-MM-dd}", msg.Kind, "morning");
            Check($"Morning lines {date:yyyy-MM-dd}", msg.Lines.Count >= 4);

            var eveMsg = ReminderPlanner.BuildEve(date, cal, syn, includeWeekly: true);
            if (eveMsg is not null)
            {
                string eveAll = eveMsg.Title + "\n" + string.Join("\n", eveMsg.Lines);
                Check($"AM eve {date:yyyy-MM-dd} is Amharic only", HasEthiopic(eveMsg.Title) && !HasAsciiDigit(eveAll), eveAll);
                Eq($"Eve target {date:yyyy-MM-dd}", eveMsg.TargetDate, date.AddDays(1));
            }
        }

        Loc.SetLanguage("am");
        var amGenna = ReminderPlanner.BuildMorning(D(2027, 1, 7), cal, syn);
        Check("AM morning on Genna names the feast", amGenna.Lines.Any(l => l.Contains("በዓል") && l.Contains("ገና")), string.Join(" | ", amGenna.Lines));
        var amNebiyat = ReminderPlanner.BuildMorning(D(2026, 12, 29), cal, syn);
        Check("AM morning on Tahsas 20 names Nebiyat with progress", amNebiyat.Lines.Any(l => l.Contains("ጾመ ነቢያት") && l.Contains("ቀን ፴፮ ከ፵፬")), string.Join(" | ", amNebiyat.Lines));
        Check("AM morning on Tahsas 20 includes Synaxarium count", amNebiyat.Lines.Any(l => l.StartsWith("ስንክሳር (፪)፦")), string.Join(" | ", amNebiyat.Lines));
        var amPascha = ReminderPlanner.BuildMorning(D(2027, 5, 6), cal, syn);
        Check("AM morning in Paschal season notes no fasting", amPascha.Lines.Any(l => l.Contains("የትንሣኤ ወቅት") && l.Contains("ጾም የለም") && l.Contains("ከ፶")), string.Join(" | ", amPascha.Lines));
        var amEveGenna = ReminderPlanner.BuildEve(D(2027, 1, 6), cal, syn, true);
        Check("AM eve before Genna announces the feast", amEveGenna is not null && amEveGenna.Lines.Any(l => l.StartsWith("ነገ በዓል፦") && l.Contains("ገና")), amEveGenna is null ? "null" : string.Join(" | ", amEveGenna.Lines));
        var amEveWeekly = ReminderPlanner.BuildEve(D(2027, 1, 12), cal, syn, true);
        Check("AM eve Tuesday -> weekly Wednesday fast", amEveWeekly is not null && amEveWeekly.Lines.Any(l => l.StartsWith("የሳምንት ጾም፦") && l.Contains("ረቡዕ")), amEveWeekly is null ? "null" : string.Join(" | ", amEveWeekly.Lines));
        Check("AM eve weekly excluded -> no message", ReminderPlanner.BuildEve(D(2027, 1, 12), cal, syn, false) is null);
        var amEveLent = ReminderPlanner.BuildEve(D(2027, 3, 7), cal, syn, false);
        Check("AM eve before Great Lent announces the fast", amEveLent is not null && amEveLent.Lines.Any(l => l.StartsWith("ጾም ይጀምራል፦") && l.Contains("ዓቢይ ጾም")), amEveLent is null ? "null" : string.Join(" | ", amEveLent.Lines));
        var amEveNineveh = ReminderPlanner.BuildEve(D(2027, 2, 21), cal, syn, false);
        Check("AM eve before Nineveh announces the fast", amEveNineveh is not null && amEveNineveh.Lines.Any(l => l.StartsWith("ጾም ይጀምራል፦") && l.Contains("ነነዌ")), amEveNineveh is null ? "null" : string.Join(" | ", amEveNineveh.Lines));
        Check("AM eve mid-fast with no event is quiet", ReminderPlanner.BuildEve(D(2027, 2, 23), cal, syn, true) is null);
        Check("AM eve Paschal weekday with no event is quiet", ReminderPlanner.BuildEve(D(2027, 5, 5), cal, syn, true) is null);
        var amTest = ReminderPlanner.BuildTest(D(2026, 12, 29), cal, syn);
        Check("AM test reminder", amTest.Kind == "test" && amTest.Title == "የሙከራ ማስታወሻ" && amTest.Lines.SequenceEqual(ReminderPlanner.BuildMorning(D(2026, 12, 29), cal, syn).Lines));

        Loc.SetLanguage("en");
        var enGenna = ReminderPlanner.BuildMorning(D(2027, 1, 7), cal, syn);
        Check("EN morning on Genna", enGenna.Title == "Today in the Church" && enGenna.Lines.Any(l => l.StartsWith("Feast:") && l.Contains("Genna")) && enGenna.Lines[0].StartsWith("Thursday, Tahsas 29, 2019 E.C."), string.Join(" | ", enGenna.Lines));
        Check("EN morning on Paschal day", ReminderPlanner.BuildMorning(D(2027, 5, 6), cal, syn).Lines.Any(l => l.Contains("Paschal season") && l.Contains("day 5 of 50")));
        Check("EN morning non-fasting ordinary day", ReminderPlanner.BuildMorning(D(2027, 1, 10), cal, syn).Lines.Contains("Not a fasting day"));
        Loc.SetLanguage("am");
        Check("AM morning non-fasting ordinary day", ReminderPlanner.BuildMorning(D(2027, 1, 10), cal, syn).Lines.Contains("ዛሬ የጾም ቀን አይደለም"));
        Loc.SetLanguage("en");
        var enEveGenna = ReminderPlanner.BuildEve(D(2027, 1, 6), cal, syn, true);
        Check("EN eve before Genna", enEveGenna is not null && enEveGenna.Title == "Tomorrow in the Church" && enEveGenna.Lines.Any(l => l.StartsWith("Tomorrow's feast:") && l.Contains("Genna")));
        var enEveWeekly = ReminderPlanner.BuildEve(D(2027, 1, 12), cal, syn, true);
        Check("EN eve weekly fast", enEveWeekly is not null && enEveWeekly.Lines.Any(l => l == "Weekly fast: Wednesday"));
        Check("EN eve weekly excluded", ReminderPlanner.BuildEve(D(2027, 1, 12), cal, syn, false) is null);
        Check("EN eve before Lent", ReminderPlanner.BuildEve(D(2027, 3, 7), cal, syn, true)?.Lines.Any(l => l.StartsWith("A fast begins:") && l.Contains("Great Lent")) == true);
        Check("EN eve mid-fast quiet", ReminderPlanner.BuildEve(D(2027, 2, 23), cal, syn, true) is null);
        Eq("EN test reminder", ReminderPlanner.BuildTest(D(2026, 12, 29), cal, syn).Title, "Test reminder");

        // Restore the default UI language for any caller that keeps running.
        Loc.SetLanguage(Loc.Amharic);

        Console.OutputEncoding = Encoding.UTF8;
        Console.WriteLine($"Seneksar self-test: {passed} passed, {failed} failed");
        if (failed > 0) Console.WriteLine(log.ToString());
        Console.WriteLine($"Synaxarium: {pageCount} pages, {entryCount} commemorations");
        Console.WriteLine($"2019 E.C.: Fasika {CalendarMath.JdnToGregorian(c19.FasikaJdn):yyyy-MM-dd}; Lent {CalendarMath.JdnToGregorian(c19.LentStartJdn):yyyy-MM-dd} to {CalendarMath.JdnToGregorian(c19.FasikaJdn - 1):yyyy-MM-dd}");
        return failed == 0 ? 0 : 1;
    }
}
