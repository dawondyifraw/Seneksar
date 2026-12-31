using System.Collections.Concurrent;

namespace Seneksar.Calendar;

public enum FeastRank
{
    Major,
    Minor,
    Marian,
    Saint,
    National,
}

public enum FastObservance
{
    Required,
    Voluntary,
}

public sealed record MonthlyCommemoration(string Id, string NameEn, string NameAm)
{
    public string Label => $"{NameEn} · {NameAm}";
}

public sealed class FeastOccurrence
{
    public required string Id { get; init; }
    public required string NameEn { get; init; }
    public required string NameAm { get; init; }
    public required string ShortEn { get; init; }
    public required string Description { get; init; }
    public string DescriptionAm { get; init; } = "";
    public required FeastRank Rank { get; init; }
    public required DateOnly Date { get; init; }
    public required EthiopianDate Ethiopian { get; init; }
    public bool IsMovable { get; init; }
    public string? MonthlyId { get; init; }

    public string RankLabel => Rank switch
    {
        FeastRank.Major => "Major feast",
        FeastRank.Minor => "Feast of the Lord",
        FeastRank.Marian => "Marian feast",
        FeastRank.Saint => "Saint's feast",
        FeastRank.National => "National observance",
        _ => "Feast",
    };
}

public sealed class FastStatus
{
    public required string Id { get; init; }
    public required string NameEn { get; init; }
    public required string NameAm { get; init; }
    public required string Description { get; init; }
    public string DescriptionAm { get; init; } = "";
    public required FastObservance Observance { get; init; }
    public bool IsWeekly { get; init; }
    public int DayNumber { get; init; }
    public int TotalDays { get; init; }
    public bool IsStrictEve { get; init; }
    public string? EveNoteEn { get; init; }
    public string? EveNoteAm { get; init; }
    public bool HasProgress => TotalDays > 0 && DayNumber > 0;
    public double Progress => HasProgress ? Math.Clamp((double)DayNumber / TotalDays, 0, 1) : 0;
}

public sealed class DayInfo
{
    public required DateOnly Date { get; init; }
    public required EthiopianDate Ethiopian { get; init; }
    public required IReadOnlyList<FeastOccurrence> Feasts { get; init; }
    public required IReadOnlyList<MonthlyCommemoration> Monthly { get; init; }
    public FastStatus? Fast { get; init; }
    public bool IsPaschalSeason { get; init; }
    public int PaschalDay { get; init; }
    public bool IsFastDay => Fast != null;
    public bool IsRequiredFast => Fast?.Observance == FastObservance.Required;
    public bool IsVoluntaryFast => Fast?.Observance == FastObservance.Voluntary;
    public bool HasMajorFeast => Feasts.Any(f => f.Rank == FeastRank.Major);
    public bool IsWeeklyFast => Fast?.IsWeekly == true;
    public bool IsSunday => Date.DayOfWeek == DayOfWeek.Sunday;
}

public sealed class UpcomingEvent
{
    public required DateOnly Date { get; init; }
    public required EthiopianDate Ethiopian { get; init; }
    public required string Kind { get; init; } // "feast" or "fast"
    public FeastRank? Rank { get; init; }
    public required string TitleEn { get; init; }
    public required string TitleAm { get; init; }
    public string? Detail { get; init; }
    public string? DetailAm { get; init; }
    public string? Key { get; init; }
    public bool IsFast => Kind == "fast";
}

public sealed class YearContext
{
    public int Year { get; init; }
    public int AmeteAlem { get; init; }
    public string EvangelistEn { get; init; } = "";
    public string EvangelistAm { get; init; } = "";
    public string EvangelistSymbol { get; init; } = "";
    public int NewYearJdn { get; init; }
    public int NextNewYearJdn { get; init; }
    public int GennaJdn { get; init; }
    public int TimketJdn { get; init; }
    public int FasikaJdn { get; init; }
    public int LentStartJdn { get; init; }
    public int NinevehStartJdn { get; init; }
    public int DebreZeitJdn { get; init; }
    public int HosannaJdn { get; init; }
    public int SikletJdn { get; init; }
    public int ErgetJdn { get; init; }
    public int PeraklitosJdn { get; init; }
    public int RikbeKahnatJdn { get; init; }
    public int PaschalEndJdn { get; init; }
    public int HawaryatStartJdn { get; init; }
    public int HawaryatEndJdn { get; init; }
    public int NebiyatStartJdn { get; init; }
    public int NebiyatEndJdn { get; init; }
    public int FilsetaStartJdn { get; init; }
    public int FilsetaEndJdn { get; init; }
    public int TsigeStartJdn { get; init; }
    public int TsigeEndJdn { get; init; }
    public int SibketJdn { get; init; }
    public int BirhanJdn { get; init; }
    public int NolawiJdn { get; init; }
}

/// <summary>
/// Ethiopian Orthodox Tewahedo calendar rules: Bahire Hasab movable feasts,
/// fixed feasts, monthly commemorations and the canonical fasts.
/// </summary>
public sealed class EcclesiasticalCalendar
{
    private readonly ConcurrentDictionary<int, YearContext> _contexts = new();

    private sealed record FixedFeast(
        int Month, int Day, string Id, string En, string Am, string ShortEn,
        string Desc, string DescAm, FeastRank Rank, string? MonthlyId);

    private static readonly FixedFeast[] FixedFeasts =
    {
        new(1, 1, "enkutatash", "Enkutatash (Ethiopian New Year)", "እንቁጣጣሽ (የኢትዮጵያ አዲስ ዓመት)", "Enkutatash",
            "Ethiopian New Year — a national and cultural celebration marking the first day of Meskerem.",
            "የኢትዮጵያ አዲስ ዓመት — የመስከረም መጀመሪያ ቀን የሚከበር ብሔራዊና ባህላዊ በዓል።", FeastRank.National, null),
        new(1, 17, "meskel", "Meskel (Finding of the True Cross)", "መስቀል (የእውነተኛው መስቀል ማግኘት)", "Meskel",
            "Commemorates the finding of the True Cross by St. Helena; the Demera bonfire is lit on the eve.",
            "ቅድስት እሌኒ እውነተኛውን የጌታ መስቀል ያገኘችበት በዓል፤ ከበዓሉ በፊት በምሽት ደመራ ይነዳል።", FeastRank.Major, null),
        new(2, 5, "gebre-menfes-kidus", "Abune Gebre Menfes Kidus", "አቡነ ገብረ መንፈስ ቅዱስ", "Abune Gebre Menfes Kidus",
            "Feast of the great desert father, beloved in Ethiopia for his ascetic life and his care for all creation.",
            "በጾምና በጸሎት የኖረ፣ ለፍጥረት ሁሉ ርኅራኄ ያለው ታላቅ የበረሃ አባት።", FeastRank.Saint, null),
        new(2, 14, "aregawi", "Abune Aregawi", "አቡነ አረጋዊ", "Abune Aregawi",
            "One of the Nine Saints who came to Ethiopia in the fifth century and strengthened the Orthodox faith.",
            "በአምስተኛው መቶ ክፍለ ዘመን ወደ ኢትዮጵያ ከመጡት ዘጠኙ ቅዱሳን አንዱ፤ የደብረ ዳሞ መሥራች።", FeastRank.Saint, null),
        new(3, 12, "hidar-michael", "Hidar Michael (Annual Feast of St. Michael)", "ኅዳር ሚካኤል", "Hidar Michael",
            "Annual feast of St. Michael the Archangel, also commemorated on the 12th of every month.",
            "የቅዱስ ሚካኤል ሊቀ መላእክት ታላቁ አመታዊ በዓል፤ በየወሩ በ፲፪ ቀንም ይታሰባል።", FeastRank.Saint, "m12"),
        new(3, 21, "tsion-mariam", "Tsion Mariam (Our Lady Mary of Zion)", "ጽዮን ማርያም", "Tsion Mariam",
            "Feast of Our Lady Mary of Zion, also commemorated on the 21st of every month.",
            "የአምላክ እናት ቅድስት ማርያም የጽዮን በዓል፤ በየወሩ በ፳፩ ቀንም ይታሰባል።", FeastRank.Marian, "m21"),
        new(4, 19, "kulubi-gabriel", "Kulubi Gabriel (Annual Feast of St. Gabriel)", "ቁሉቢ ገብርኤል", "Kulubi Gabriel",
            "Annual pilgrimage feast of St. Gabriel at Kulubi, also commemorated on the 19th of every month.",
            "በቁሉቢ የሚከበረው የቅዱስ ገብርኤል ታላቅ የሐጅ በዓል፤ በየወሩ በ፲፱ ቀንም ይታሰባል።", FeastRank.Saint, "m19"),
        new(5, 12, "kana-zegelila", "Kana Zegelila (Wedding at Cana)", "ከና ዘገሊላ", "Kana Zegelila",
            "The Lord's first miracle at the wedding feast in Cana of Galilee.",
            "ጌታችን በከና ዘገሊላ በሰርግ ቤት የፈጸመው የመጀመሪያ ተአምር።", FeastRank.Minor, null),
        new(6, 16, "kidane-mihret", "Kidane Mihret (Covenant of Mercy)", "ኪዳነ ምሕረት", "Kidane Mihret",
            "The Covenant of Mercy of Our Lady Mary — the annual feast, also commemorated on the 16th of every month.",
            "የአምላክ እናት ቅድስት ማርያም የኪዳነ ምሕረት በዓል፤ በየወሩ በ፲፮ ቀንም ይታሰባል።", FeastRank.Marian, "m16"),
        new(6, 23, "adwa", "Adwa Victory Day", "የአድዋ ድል በዓል", "Adwa Victory Day",
            "National holiday commemorating the Ethiopian victory at Adwa in 1896.",
            "በ፲፰፻፺፮ እ.ኤ.አ. በአድዋ የተገኘውን የኢትዮጵያ ድል የሚያስታውስ ብሔራዊ በዓል።", FeastRank.National, null),
        new(7, 29, "bisrat", "Bisrat (Annunciation)", "ብስራት (የገብርኤል ስብከት)", "Annunciation",
            "The Archangel Gabriel announces to the Virgin Mary that she will conceive Christ.",
            "ቅዱስ ገብርኤል ለድንግል ማርያም ክርስቶስን እንደምትፀንስ የሰበከበት በዓል።", FeastRank.Major, null),
        new(8, 1, "lideta-mariam", "Lideta Mariam (Nativity of Mary)", "ልደታ ማርያም", "Lideta Mariam",
            "Nativity of the Virgin Mary, also commemorated on the 1st of every month.",
            "የቅድስት ድንግል ማርያም ልደት፤ በየወሩ በ፩ ቀንም ይታሰባል።", FeastRank.Marian, "m1"),
        new(8, 21, "debre-mitmaq", "Debre Mitmaq (Apparition of Mary)", "ደብረ ምጥማቅ", "Debre Mitmaq",
            "Apparition of Our Lady Mary at Debre Mitmaq; also commemorated on the 21st of every month.",
            "ቅድስት ማርያም በደብረ ምጥማቅ የተገለጠችበት በዓል፤ በየወሩ በ፳፩ ቀንም ይታሰባል።", FeastRank.Marian, "m21"),
        new(9, 5, "patriots-day", "Patriots' Victory Day", "የአርበኞች ቀን", "Patriots' Victory Day",
            "National holiday commemorating the Ethiopian Patriots' victory in 1941.",
            "በ፲፱፻፵፩ እ.ኤ.አ. የኢትዮጵያ አርበኞች ድል ያገኙበትን ቀን የሚያስታውስ ብሔራዊ በዓል።", FeastRank.National, null),
        new(9, 20, "derg-downfall", "Downfall of the Derg Regime Day", "የደርግ ውድቀት ቀን", "Downfall of the Derg",
            "National holiday marking the fall of the Derg regime in 1991.",
            "በ፲፱፻፺፩ እ.ኤ.አ. የደርግ አገዛዝ የወደቀበትን ቀን የሚያስታውስ ብሔራዊ በዓል።", FeastRank.National, null),
        new(11, 5, "peter-paul", "Saints Peter and Paul", "ቅዱሳን ጴጥሮስ ወጳውሎስ", "Sts. Peter & Paul",
            "Feast of the holy Apostles Peter and Paul, which closes the Apostles' fast.",
            "የቅዱሳን ሐዋርያት ጴጥሮስና ጳውሎስ በዓል፤ የሐዋርያትን ጾም የሚዘጋ በዓል።", FeastRank.Saint, null),
        new(12, 13, "debre-tabor", "Debre Tabor (Buhe — Transfiguration)", "ደብረ ታቦር (ቡሄ)", "Debre Tabor (Buhe)",
            "The Transfiguration of the Lord on Mount Tabor; celebrated with Buhe songs and bonfires.",
            "ጌታችን በታቦር ተራራ የተመሰገነበት በዓል፤ በቡሄ ዝማሬና በእሳት ማቀጣጠል ይከበራል።", FeastRank.Major, null),
        new(12, 16, "filseta", "Filseta (Assumption of the Virgin Mary)", "ፍልሰታ (ዕርገተ ማርያም)", "Filseta (Assumption)",
            "The Dormition and Assumption of Our Lady Mary, ending the fifteen-day Filseta fast.",
            "የአምላክ እናት ቅድስት ማርያም ዕርገት፤ የአስራ አምስት ቀን የፍልሰታን ጾም የሚዘጋ በዓል።", FeastRank.Major, null),
    };

    private static readonly Dictionary<(int Month, int Day), List<FixedFeast>> FixedLookup = BuildFixedLookup();

    private static readonly Dictionary<int, MonthlyCommemoration> MonthlyTable = new()
    {
        [1] = new("m1", "Lideta (Nativity of Mary)", "ልደታ ማርያም"),
        [3] = new("m3", "Beata (Presentation of Mary)", "በዓታ ማርያም"),
        [5] = new("m5", "Abo (Abune Gebre Menfes Kidus)", "አቦ ገብረ መንፈስ ቅዱስ"),
        [7] = new("m7", "Holy Trinity", "ቅድስት ሥላሴ"),
        [8] = new("m8", "Arbaetu Ensesa (Four Living Creatures)", "አርባዕቱ እንስሳ"),
        [12] = new("m12", "St. Michael the Archangel", "ቅዱስ ሚካኤል"),
        [13] = new("m13", "St. Raphael the Archangel", "ቅዱስ ሩፋኤል"),
        [15] = new("m15", "St. Kirkos (Cyricus)", "ቅዱስ ቅርቆስ"),
        [16] = new("m16", "Kidane Mihret (Covenant of Mercy)", "ኪዳነ ምሕረት"),
        [17] = new("m17", "St. Stephen", "ቅዱስ እስጢፋኖስ"),
        [19] = new("m19", "St. Gabriel the Archangel", "ቅዱስ ገብርኤል"),
        [21] = new("m21", "St. Mary, the Virgin", "ቅድስት ማርያም"),
        [22] = new("m22", "St. Uriel the Archangel", "ቅዱስ ኡራኤል"),
        [23] = new("m23", "St. George the Martyr", "ቅዱስ ጊዮርጊስ"),
        [24] = new("m24", "Abune Tekle Haymanot", "አቡነ ተክለ ሃይማኖት"),
        [25] = new("m25", "St. Mercurius", "ቅዱስ መርቆሬዎስ"),
        [26] = new("m26", "St. Joseph", "ቅዱስ ዮሴፍ"),
        [27] = new("m27", "Medhane Alem (Saviour of the World)", "መድኃኔዓለም"),
        [28] = new("m28", "Amanuel (Emmanuel)", "አማኑኤል"),
        [29] = new("m29", "Beale Wold (Nativity of Christ)", "በዓለ ወልድ"),
        [30] = new("m30", "St. John the Baptist", "ቅዱስ ዮሐንስ መጥምቅ"),
    };

    private static Dictionary<(int, int), List<FixedFeast>> BuildFixedLookup()
    {
        var lookup = new Dictionary<(int, int), List<FixedFeast>>();
        foreach (var feast in FixedFeasts)
        {
            var key = (feast.Month, feast.Day);
            if (!lookup.TryGetValue(key, out var list))
            {
                list = new List<FixedFeast>();
                lookup[key] = list;
            }
            list.Add(feast);
        }
        return lookup;
    }

    // ---------------------------------------------------------------------
    // Year context and computus
    // ---------------------------------------------------------------------

    public YearContext GetYearContext(int ethiopianYear)
    {
        return _contexts.GetOrAdd(ethiopianYear, BuildYearContext);
    }

    private static YearContext BuildYearContext(int year)
    {
        int newYear = CalendarMath.EthiopianToJdn(year, 1, 1);
        int nextNewYear = CalendarMath.EthiopianToJdn(year + 1, 1, 1);

        // Genna is fixed to 25 December in the Julian calendar = 7 January Gregorian (1900–2099).
        int genna = CalendarMath.GregorianToJdn(year + 8, 1, 7);
        int timket = CalendarMath.EthiopianToJdn(year, 5, 11);

        // Fasika: Orthodox (Julian) Easter of Gregorian year year+8, converted via JDN.
        int fasika = OrthodoxEasterJdn(year + 8);
        int awd = fasika + 50; // first day after Pentecost (Monday)
        int paschalEnd = fasika + 49;

        int nebiyatStart = CalendarMath.EthiopianToJdn(year, 3, 15);
        int nebiyatEnd = genna - 1;
        int hawaryatEnd = CalendarMath.EthiopianToJdn(year, 11, 4);
        int filsetaStart = CalendarMath.EthiopianToJdn(year, 12, 1);
        int filsetaEnd = CalendarMath.EthiopianToJdn(year, 12, 15);
        int tsigeStart = CalendarMath.EthiopianToJdn(year, 1, 26);
        int tsigeEnd = CalendarMath.EthiopianToJdn(year, 3, 5);

        // First three Sundays of the Advent fast: Sibket, Birhan, Nolawi.
        int firstSunday = nebiyatStart;
        while (CalendarMath.JdnToGregorian(firstSunday).DayOfWeek != DayOfWeek.Sunday) firstSunday++;

        return new YearContext
        {
            Year = year,
            AmeteAlem = year + 5500,
            EvangelistEn = CalendarMath.EvangelistEnglish(year),
            EvangelistAm = CalendarMath.EvangelistAmharic(year),
            EvangelistSymbol = CalendarMath.EvangelistSymbol(year),
            NewYearJdn = newYear,
            NextNewYearJdn = nextNewYear,
            GennaJdn = genna,
            TimketJdn = timket,
            FasikaJdn = fasika,
            LentStartJdn = fasika - 55,
            NinevehStartJdn = fasika - 69, // Lent starts 14 days after Nineveh begins
            DebreZeitJdn = fasika - 28,
            HosannaJdn = fasika - 7,
            SikletJdn = fasika - 2,
            ErgetJdn = fasika + 39,
            PeraklitosJdn = fasika + 49,
            RikbeKahnatJdn = fasika + 24,
            PaschalEndJdn = paschalEnd,
            HawaryatStartJdn = awd,
            HawaryatEndJdn = hawaryatEnd,
            NebiyatStartJdn = nebiyatStart,
            NebiyatEndJdn = nebiyatEnd,
            FilsetaStartJdn = filsetaStart,
            FilsetaEndJdn = filsetaEnd,
            TsigeStartJdn = tsigeStart,
            TsigeEndJdn = tsigeEnd,
            SibketJdn = firstSunday,
            BirhanJdn = firstSunday + 7,
            NolawiJdn = firstSunday + 14,
        };
    }

    /// <summary>
    /// Julian (Orthodox) Easter using the Meeus Julian computus, returned as an absolute JDN.
    /// </summary>
    public static int OrthodoxEasterJdn(int year)
    {
        int a = year % 4;
        int b = year % 7;
        int c = year % 19;
        int d = (19 * c + 15) % 30;
        int e = (2 * a + 4 * b - d + 34) % 7;
        int month = (d + e + 114) / 31;
        int day = ((d + e + 114) % 31) + 1;
        return CalendarMath.JulianToJdn(year, month, day);
    }

    public static DateOnly OrthodoxEasterDate(int gregorianYear) =>
        CalendarMath.JdnToGregorian(OrthodoxEasterJdn(gregorianYear));

    // ---------------------------------------------------------------------
    // Per-day information
    // ---------------------------------------------------------------------

    public DayInfo GetDayInfo(DateOnly date)
    {
        int jdn = CalendarMath.GregorianToJdn(date);
        var eth = CalendarMath.JdnToEthiopian(jdn);
        var ctx = GetYearContext(eth.Year);
        var feasts = new List<FeastOccurrence>();

        // Fixed feasts
        if (FixedLookup.TryGetValue((eth.Month, eth.Day), out var fixedList))
        {
            foreach (var f in fixedList)
            {
                feasts.Add(new FeastOccurrence
                {
                    Id = f.Id, NameEn = f.En, NameAm = f.Am, ShortEn = f.ShortEn,
                    Description = f.Desc, DescriptionAm = f.DescAm, Rank = f.Rank, Date = date, Ethiopian = eth,
                    IsMovable = false, MonthlyId = f.MonthlyId,
                });
            }
        }

        // The Nativity and Theophany are fixed to Gregorian 7 and 19/20 January.
        if (jdn == ctx.GennaJdn)
        {
            AddFeast(feasts, jdn, "genna", "Genna (Nativity of Christ)", "ገና (የክርስቶስ ልደት)", "Genna (Nativity)",
                "Christmas — the Nativity of Our Lord and Saviour Jesus Christ, always kept on January 7.",
                "የጌታችንና የመድኃኒታችን የኢየሱስ ክርስቶስ ልደት — ሁልጊዜ በጃንዩወሪ ፯ ቀን ይከበራል።",
                FeastRank.Major, jdn, false);
        }
        if (jdn == ctx.TimketJdn)
        {
            AddFeast(feasts, jdn, "timket", "Timket (Epiphany)", "ጥምቀት (የጌታ መጠመቅ)", "Timket (Epiphany)",
                "The Baptism of Our Lord in the River Jordan. Ketera, the eve, is kept on Tir 10.",
                "ጌታችን በዮርዳኖስ ወንዝ የተጠመቀበት በዓል፤ ከተራ በጥር ፲ ቀን ምሽት ይከበራል።",
                FeastRank.Major, jdn, false);
        }

        // Movable feasts of the Bahire Hasab
        AddFeast(feasts, jdn, "debre-zeit", "Debre Zeit (Mid-Lent Sunday)", "ደብረ ዘይት", "Debre Zeit",
            "The Feast of the Mount of Olives, kept on the 28th day of the Great Lent.",
            "የደብረ ዘይት በዓል፤ በዓቢይ ጾም በ፳፰ኛው ቀን ይከበራል።", FeastRank.Minor, ctx.DebreZeitJdn, true);
        AddFeast(feasts, jdn, "hosanna", "Hosanna (Palm Sunday)", "ሆሣዕና", "Hosanna",
            "The Entry of the Lord into Jerusalem, one week before Fasika.",
            "ጌታችን ወደ ኢየሩሳሌም የገባበት በዓል፤ ከፋሲካ አንድ ሳምንት በፊት።", FeastRank.Major, ctx.HosannaJdn, true);
        AddFeast(feasts, jdn, "siklet", "Siklet (Good Friday)", "ስቅለት", "Siklet (Good Friday)",
            "The Crucifixion and death of Our Lord on the Cross.",
            "ጌታችን በመስቀል ላይ የተሰቀለበትና የሞተበት ቀን።", FeastRank.Major, ctx.SikletJdn, true);
        AddFeast(feasts, jdn, "fasika", "Fasika (Easter)", "ትንሣኤ", "Fasika (Easter)",
            "The Resurrection of Our Lord and Saviour Jesus Christ — the feast of feasts.",
            "የጌታችንና የመድኃኒታችን የኢየሱስ ክርስቶስ ትንሣኤ — የበዓላት በዓል።", FeastRank.Major, ctx.FasikaJdn, true);
        AddFeast(feasts, jdn, "rikbe-kahnat", "Rikbe Kahnat (Meeting of Priests)", "ርክበ ካህናት", "Rikbe Kahnat",
            "A movable feast of the priesthood, kept on the Wednesday after Mid-Pentecost.",
            "የካህናት ርክበ ካህናት በዓል፤ ከጰራቅሊጦስ በኋላ በሚገኘው ረቡዕ ይከበራል።", FeastRank.Minor, ctx.RikbeKahnatJdn, true);
        AddFeast(feasts, jdn, "erget", "Erget (Ascension)", "ዕርገት", "Erget (Ascension)",
            "The Ascension of Our Lord into heaven, forty days after Fasika.",
            "ጌታችን ከፋሲካ አርባ ቀናት በኋላ ወደ ሰማይ ያረገበት በዓል።", FeastRank.Major, ctx.ErgetJdn, true);
        AddFeast(feasts, jdn, "peraklitos", "Peraklitos (Pentecost)", "ጰራቅሊጦስ", "Peraklitos (Pentecost)",
            "The Descent of the Holy Spirit upon the Apostles, fifty days after Fasika.",
            "መንፈስ ቅዱስ በሐዋርያት ላይ ከፋሲካ አምሳ ቀናት በኋላ የወረደበት በዓል።", FeastRank.Major, ctx.PeraklitosJdn, true);
        AddFeast(feasts, jdn, "sibket", "Sibket (First Sunday of Advent)", "ስብከት", "Sibket",
            "The first Sunday of Tsome Nebiyat, recalling the preaching of the prophets who foretold the Messiah.",
            "የጾመ ነቢያት የመጀመሪያ እሑድ፤ መሲሑን የተነበዩትን ነቢያት ስብከት የሚያስታውስ።", FeastRank.Minor, ctx.SibketJdn, true);
        AddFeast(feasts, jdn, "birhan", "Birhan (Second Sunday of Advent)", "ብርሃን", "Birhan",
            "The second Sunday of Tsome Nebiyat, celebrating the Light who came into the world.",
            "የጾመ ነቢያት ሁለተኛ እሑድ፤ ወደ ዓለም የመጣውን ብርሃን የሚያከብር።", FeastRank.Minor, ctx.BirhanJdn, true);
        AddFeast(feasts, jdn, "nolawi", "Nolawi (Third Sunday of Advent)", "ኖላዊ", "Nolawi",
            "The third Sunday of Tsome Nebiyat, honouring Christ the Good Shepherd.",
            "የጾመ ነቢያት ሦስተኛ እሑድ፤ እረኛውን ክርስቶስን የሚያከብር።", FeastRank.Minor, ctx.NolawiJdn, true);

        feasts.Sort((x, y) =>
        {
            int rx = RankPriority(x.Rank), ry = RankPriority(y.Rank);
            return rx != ry ? rx.CompareTo(ry) : string.CompareOrdinal(x.NameEn, y.NameEn);
        });

        // Monthly commemoration (the twelve 30-day months only)
        var monthly = new List<MonthlyCommemoration>();
        if (eth.Month <= 12 && MonthlyTable.TryGetValue(eth.Day, out var commemoration))
        {
            if (!feasts.Any(f => f.MonthlyId == commemoration.Id))
                monthly.Add(commemoration);
        }

        bool isPaschal = jdn >= ctx.FasikaJdn && jdn <= ctx.PaschalEndJdn;
        var fast = ComputeFast(jdn, ctx, isPaschal);

        return new DayInfo
        {
            Date = date,
            Ethiopian = eth,
            Feasts = feasts,
            Monthly = monthly,
            Fast = fast,
            IsPaschalSeason = isPaschal,
            PaschalDay = isPaschal ? jdn - ctx.FasikaJdn + 1 : 0,
        };
    }

    private static int RankPriority(FeastRank rank) => rank switch
    {
        FeastRank.Major => 0,
        FeastRank.National => 1,
        FeastRank.Marian => 2,
        FeastRank.Minor => 3,
        _ => 4,
    };

    private static void AddFeast(List<FeastOccurrence> list, int todayJdn, string id, string en, string am, string shortEn,
        string desc, string descAm, FeastRank rank, int feastJdn, bool movable, string? monthlyId = null)
    {
        if (feastJdn != todayJdn) return;
        list.Add(new FeastOccurrence
        {
            Id = id, NameEn = en, NameAm = am, ShortEn = shortEn, Description = desc, DescriptionAm = descAm,
            Rank = rank, Date = CalendarMath.JdnToGregorian(feastJdn), Ethiopian = CalendarMath.JdnToEthiopian(feastJdn),
            IsMovable = movable, MonthlyId = monthlyId,
        });
    }

    private static FastStatus? ComputeFast(int jdn, YearContext ctx, bool isPaschal)
    {
        // 1. Required fasting seasons
        if (jdn >= ctx.LentStartJdn && jdn <= ctx.FasikaJdn - 1)
        {
            return new FastStatus
            {
                Id = "abiy", NameEn = "Abiy Tsom (Great Lent)", NameAm = "ዓቢይ ጾም",
                Description = "The Great Fast of 55 days before Fasika — the strictest fast of the year. No meat, dairy, eggs or animal products are taken, and one meal a day after the ninth hour is customary.",
                DescriptionAm = "ከፋሲካ በፊት የሚጾም የአምሳ አምስት ቀን ዓቢይ ጾም — የዓመቱ እጅግ ጽኑ ጾም። ሥጋ፣ ወተት፣ እንቁላልና የእንስሳት ውጤቶች አይመገቡም፤ ከዘጠነኛው ሰዓት በኋላ በቀን አንድ ጊዜ መመገብ ልማድ ነው።",
                Observance = FastObservance.Required, DayNumber = jdn - ctx.LentStartJdn + 1, TotalDays = 55,
            };
        }
        if (jdn >= ctx.NinevehStartJdn && jdn <= ctx.NinevehStartJdn + 2)
        {
            return new FastStatus
            {
                Id = "nineveh", NameEn = "Tsome Nenewe (Fast of Nineveh)", NameAm = "ጾመ ነነዌ",
                Description = "Three days of repentance recalling the people of Nineveh who turned from their ways at the preaching of the Prophet Jonah.",
                DescriptionAm = "ነቢዩ ዮናስ በሰበከላቸው ጊዜ ከክፉ መንገዳቸው የተመለሱትን የነነዌ ሰዎች የሚያስታውስ የሦስት ቀን የንስሐ ጾም።",
                Observance = FastObservance.Required, DayNumber = jdn - ctx.NinevehStartJdn + 1, TotalDays = 3,
            };
        }
        if (jdn >= ctx.HawaryatStartJdn && jdn <= ctx.HawaryatEndJdn)
        {
            int total = ctx.HawaryatEndJdn - ctx.HawaryatStartJdn + 1;
            return new FastStatus
            {
                Id = "hawaryat", NameEn = "Tsome Hawaryat (Apostles' Fast)", NameAm = "ጾመ ሐዋርያት",
                Description = "The fast kept by the Apostles after Pentecost before they went out to preach, ending on the eve of the Feast of Saints Peter and Paul.",
                DescriptionAm = "ሐዋርያት ከጰራቅሊጦስ በኋላ ወደ ስብከት ከመውጣታቸው በፊት የጾሙት ጾም፤ በቅዱሳን ጴጥሮስና ጳውሎስ በዓል ዋዜማ ይጠናቀቃል።",
                Observance = FastObservance.Required, DayNumber = jdn - ctx.HawaryatStartJdn + 1, TotalDays = total,
            };
        }
        if (jdn >= ctx.FilsetaStartJdn && jdn <= ctx.FilsetaEndJdn)
        {
            return new FastStatus
            {
                Id = "filseta", NameEn = "Tsome Filseta (Fast of the Assumption)", NameAm = "ጾመ ፍልሰታ",
                Description = "Fifteen days of fasting before the Feast of the Assumption of Our Lady Mary, kept by young and old across Ethiopia.",
                DescriptionAm = "የአምላክ እናት ቅድስት ማርያም ዕርገት በዓል ከመድረሱ በፊት በመላው ኢትዮጵያ በታላቅና በሕፃናት የሚጾም የአስራ አምስት ቀን ጾም።",
                Observance = FastObservance.Required, DayNumber = jdn - ctx.FilsetaStartJdn + 1, TotalDays = 15,
            };
        }
        if (jdn >= ctx.NebiyatStartJdn && jdn <= ctx.NebiyatEndJdn)
        {
            int total = ctx.NebiyatEndJdn - ctx.NebiyatStartJdn + 1;
            bool strictEve = jdn == ctx.GennaJdn - 1;
            return new FastStatus
            {
                Id = "nebiyat", NameEn = "Tsome Nebiyat (Fast of the Prophets)", NameAm = "ጾመ ነቢያት",
                Description = "The fast before Genna, kept in hope of the coming of the Saviour whom the prophets foretold.",
                DescriptionAm = "ነቢያት የተነበዩት መድኃኒት ስለሚመጣ በተስፋ የሚጾም ከገና በፊት ያለ ጾም።",
                Observance = FastObservance.Required, DayNumber = jdn - ctx.NebiyatStartJdn + 1, TotalDays = total,
                IsStrictEve = strictEve,
                EveNoteEn = strictEve ? "Gahad of Genna — the strict eve fast before the Nativity." : null,
                EveNoteAm = strictEve ? "ገሀድ ገና — ከልደት በፊት የሚጠበቅ ጽኑ ጾም።" : null,
            };
        }

        // 2. Gahad (strict eve) of Timket
        if (jdn == ctx.TimketJdn - 1)
        {
            return new FastStatus
            {
                Id = "gahad-timket", NameEn = "Gahad of Timket (Ketera)", NameAm = "ገሀድ ጥምቀት (ከተራ)",
                Description = "The strict fast of the eve of Timket, kept in preparation for the Baptism of the Lord.",
                DescriptionAm = "ለጌታ መጠመቅ በመዘጋጀት በጥምቀት ዋዜማ የሚጠበቅ ጽኑ ጾም።",
                Observance = FastObservance.Required, DayNumber = 1, TotalDays = 1,
            };
        }

        // 3. Weekly Wednesday / Friday fast, except in the fifty days of Pascha and on Genna or Timket
        if (!isPaschal && jdn != ctx.GennaJdn && jdn != ctx.TimketJdn)
        {
            var dow = CalendarMath.JdnToGregorian(jdn).DayOfWeek;
            if (dow is DayOfWeek.Wednesday or DayOfWeek.Friday)
            {
                bool wednesday = dow == DayOfWeek.Wednesday;
                return new FastStatus
                {
                    Id = "dihnet",
                    NameEn = "Tsome Dihnet (Weekly Fast)",
                    NameAm = wednesday ? "ጾመ ድኅነት (ረቡዕ)" : "ጾመ ድኅነት (ዓርብ)",
                    Description = wednesday
                        ? "The weekly fast of Wednesday, kept in remembrance of the council that condemned the Lord. No meat, dairy, eggs or animal products are taken."
                        : "The weekly fast of Friday, kept in remembrance of the Crucifixion. No meat, dairy, eggs or animal products are taken.",
                    DescriptionAm = wednesday
                        ? "ጌታን በመኮነን ምክር ምክንያት የሚጾም የረቡዕ የሳምንት ጾም። ሥጋ፣ ወተት፣ እንቁላልና የእንስሳት ውጤቶች አይመገቡም።"
                        : "በመስቀል ላይ የተፈጸመውን ስቅለት በማስታወስ የሚጾም የዓርብ የሳምንት ጾም። ሥጋ፣ ወተት፣ እንቁላልና የእንስሳት ውጤቶች አይመገቡም።",
                    Observance = FastObservance.Required,
                    IsWeekly = true,
                };
            }
        }

        // 4. Voluntary fast of Tsome Tsige (Season of Flowers)
        if (jdn >= ctx.TsigeStartJdn && jdn <= ctx.TsigeEndJdn)
        {
            return new FastStatus
            {
                Id = "tsige", NameEn = "Tsome Tsige (Season of Flowers)", NameAm = "ጾመ ጽጌ",
                Description = "A voluntary forty-day fast kept by the devout in remembrance of the flight of the Holy Family into Egypt. It does not bind the faithful, and Wednesdays and Fridays remain weekly fasts as usual.",
                DescriptionAm = "ቅዱስ ቤተሰብ ወደ ግብጽ የሸሸበትን በማስታወስ በፈቃድ የሚጾም የአርባ ቀን ጾም። በምዕመናን ላይ ግዴታ አይጥልም፤ የረቡዕና የዓርብ ጾም እንደተለመደው ይቀጥላል።",
                Observance = FastObservance.Voluntary, DayNumber = jdn - ctx.TsigeStartJdn + 1, TotalDays = 40,
            };
        }

        return null;
    }

    // ---------------------------------------------------------------------
    // Upcoming events
    // ---------------------------------------------------------------------

    public IReadOnlyList<UpcomingEvent> GetUpcomingEvents(DateOnly from, int count = 24, int searchDays = 430)
    {
        var events = new List<UpcomingEvent>();
        var previousFast = GetDayInfo(from.AddDays(-1)).Fast;

        for (int i = 0; i < searchDays && events.Count < count; i++)
        {
            var date = from.AddDays(i);
            var info = GetDayInfo(date);
            foreach (var f in info.Feasts)
            {
                events.Add(new UpcomingEvent
                {
                    Date = date, Ethiopian = info.Ethiopian, Kind = "feast", Rank = f.Rank,
                    TitleEn = f.NameEn, TitleAm = f.NameAm, Detail = f.Description, DetailAm = f.DescriptionAm, Key = f.Id,
                });
            }

            var fast = info.Fast;
            if (fast is { Observance: FastObservance.Required, IsWeekly: false })
            {
                bool continuing = previousFast is { Observance: FastObservance.Required, IsWeekly: false }
                                  && previousFast.Id == fast.Id;
                if (!continuing)
                {
                    events.Add(new UpcomingEvent
                    {
                        Date = date, Ethiopian = info.Ethiopian, Kind = "fast",
                        TitleEn = $"{fast.NameEn} begins",
                        TitleAm = $"{fast.NameAm} ይጀምራል",
                        Detail = fast.Description, DetailAm = fast.DescriptionAm, Key = fast.Id,
                    });
                }
            }
            previousFast = fast;
        }

        return events.Take(count).ToList();
    }

    public IEnumerable<DateOnly> EnumerateEthiopianYear(int ethiopianYear)
    {
        int start = CalendarMath.EthiopianToJdn(ethiopianYear, 1, 1);
        int end = CalendarMath.EthiopianToJdn(ethiopianYear + 1, 1, 1);
        for (int jdn = start; jdn < end; jdn++)
            yield return CalendarMath.JdnToGregorian(jdn);
    }

    /// <summary>All feasts in an Ethiopian year, in date order.</summary>
    public IReadOnlyList<FeastOccurrence> GetFeastsForYear(int ethiopianYear)
    {
        var list = new List<FeastOccurrence>();
        foreach (var date in EnumerateEthiopianYear(ethiopianYear))
            list.AddRange(GetDayInfo(date).Feasts);
        return list;
    }
}
