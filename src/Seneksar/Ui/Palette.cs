using System.Windows.Media;
using Seneksar.Calendar;

namespace Seneksar.Ui;

/// <summary>
/// Frozen colours used by the code-built parts of the UI.
/// Design direction: "Midnight Aurora" — a modern, nocturnal calendar with deep
/// indigo surfaces, luminous periwinkle controls, solar amber and rose accents,
/// and mint for fasting days. Rounded tiles and soft glow replace the old paper ledger.
/// </summary>
internal static class Pal
{
    // Primary text & cool slate neutrals
    public static readonly SolidColorBrush Ink = Make("#F3F6FF");
    public static readonly SolidColorBrush InkSoft = Make("#C7D2EC");
    public static readonly SolidColorBrush Muted = Make("#93A2C2");
    public static readonly SolidColorBrush Faint = Make("#7E8EB0");
    public static readonly SolidColorBrush BodyInk = Make("#C2CDE6");
    public static readonly SolidColorBrush EthiopicInk = Make("#A5BBF0");

    // Periwinkle "iris" accent — primary interactive colour
    public static readonly SolidColorBrush DeepTeal = Make("#0D1730");
    public static readonly SolidColorBrush TealDark = Make("#A9BEFF");
    public static readonly SolidColorBrush Teal = Make("#7C9CFF");
    public static readonly SolidColorBrush TealBright = Make("#9DB5FF");
    public static readonly SolidColorBrush TealLight = Make("#1B2C57");
    public static readonly SolidColorBrush TealPale = Make("#132345");
    public static readonly SolidColorBrush TealBorder = Make("#2E4379");

    // Solar amber — feasts, highlights and the selected tile
    public static readonly SolidColorBrush Gold = Make("#F5B64C");
    public static readonly SolidColorBrush GoldBright = Make("#FFD27F");
    public static readonly SolidColorBrush GoldDeep = Make("#F6BE62");
    public static readonly SolidColorBrush GoldDark = Make("#FFD27F");
    public static readonly SolidColorBrush DarkGold = Make("#FFC27A");
    public static readonly SolidColorBrush GoldLight = Make("#2A2318");
    public static readonly SolidColorBrush GoldPale = Make("#3A2F1C");
    public static readonly SolidColorBrush GoldBorder = Make("#5A4724");
    public static readonly SolidColorBrush GoldHairline = Make("#3E321D");

    // Rose — major feasts and the close / alert accent
    public static readonly SolidColorBrush Crimson = Make("#FF7285");
    public static readonly SolidColorBrush CrimsonDark = Make("#FFA1AE");
    public static readonly SolidColorBrush CrimsonBright = Make("#FF93A2");
    public static readonly SolidColorBrush CrimsonLight = Make("#2C1926");
    public static readonly SolidColorBrush CrimsonBorder = Make("#5B2E40");
    public static readonly SolidColorBrush Red = Crimson;
    public static readonly SolidColorBrush RedDark = Make("#FFA1AE");
    public static readonly SolidColorBrush RedLight = CrimsonLight;
    public static readonly SolidColorBrush RedBorder = CrimsonBorder;

    // Mint — required fasts
    public static readonly SolidColorBrush Green = Make("#42D3A0");
    public static readonly SolidColorBrush GreenDark = Make("#6BE3B8");
    public static readonly SolidColorBrush GreenLight = Make("#10272C");
    public static readonly SolidColorBrush GreenBorder = Make("#1F4B45");
    public static readonly SolidColorBrush WeeklyFastBg = Make("#0F202B");
    public static readonly SolidColorBrush FastWeeklyBg = Make("#0F202B");

    // Sky — Marian feasts
    public static readonly SolidColorBrush Blue = Make("#6FB7FF");
    public static readonly SolidColorBrush BlueDark = Make("#9FD0FF");
    public static readonly SolidColorBrush BlueLight = Make("#14243F");
    public static readonly SolidColorBrush BlueBorder = Make("#294873");

    // Tangerine — voluntary fasts and minor feasts
    public static readonly SolidColorBrush Amber = Make("#FF9D5C");
    public static readonly SolidColorBrush AmberLight = Make("#2C1E17");
    public static readonly SolidColorBrush AmberBorder = Make("#5A3722");

    // Surfaces & rules
    public static readonly SolidColorBrush White = Make("#FFFFFF");
    public static readonly SolidColorBrush Track = Make("#0B1428");
    public static readonly SolidColorBrush SoftIvory = Make("#0D162B");
    public static readonly SolidColorBrush Card = Make("#111B33");
    public static readonly SolidColorBrush CardBorder = Make("#233356");
    public static readonly SolidColorBrush CellBorder = Make("#1B2946");
    public static readonly SolidColorBrush Rule = Make("#2A3B60");
    public static readonly SolidColorBrush RuleSoft = Make("#1D2B49");
    public static readonly SolidColorBrush HoverBg = Make("#1A2746");
    public static readonly SolidColorBrush PressedBg = Make("#22335C");
    public static readonly SolidColorBrush SandBg = Make("#18233E");
    public static readonly SolidColorBrush EntryBg = Make("#0E172B");
    public static readonly SolidColorBrush Vellum = Make("#0A1020");
    public static readonly SolidColorBrush InkRule = Make("#2B3D66");

    // Calendar cell washes — soft tonal tiles on midnight
    public static readonly SolidColorBrush CellDefault = Make("#0F1930");
    public static readonly SolidColorBrush CellFeast = Make("#1B2036");
    public static readonly SolidColorBrush CellMajor = Make("#261B30");
    public static readonly SolidColorBrush CellFast = Make("#0F232B");
    public static readonly SolidColorBrush CellVol = Make("#252015");
    public static readonly SolidColorBrush CellWeekly = Make("#0E1C2D");
    public static readonly SolidColorBrush CellToday = Make("#132345");
    public static readonly SolidColorBrush SelectedBg = Make("#203263");
    public static readonly SolidColorBrush GahadBg = Make("#2B1823");

    // Dialog headers / art mats
    public static readonly SolidColorBrush HeroCream = Make("#F3F6FF");
    public static readonly SolidColorBrush HeroGold = Make("#FFD27F");
    public static readonly SolidColorBrush HeroGoldDeep = Make("#F5B64C");
    public static readonly SolidColorBrush HeroMist = Make("#A9BEFF");
    public static readonly SolidColorBrush HeroPillBg = Make("#26FFFFFF");
    public static readonly SolidColorBrush HeroOnGold = Make("#1B1305");

    public static SolidColorBrush Make(string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex)!;
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    /// <summary>Returns the same colour with the given alpha (0-255).</summary>
    public static SolidColorBrush WithAlpha(Brush brush, byte alpha)
    {
        if (brush is SolidColorBrush solid)
        {
            var c = solid.Color;
            var tinted = new SolidColorBrush(Color.FromArgb(alpha, c.R, c.G, c.B));
            tinted.Freeze();
            return tinted;
        }
        return Make("#00000000");
    }

    public static SolidColorBrush RankForeground(FeastRank rank) => rank switch
    {
        FeastRank.Major => Crimson,
        FeastRank.National => GreenDark,
        FeastRank.Marian => BlueDark,
        FeastRank.Minor => Amber,
        _ => GoldDeep,
    };

    public static SolidColorBrush RankBackground(FeastRank rank) => rank switch
    {
        FeastRank.Major => CrimsonLight,
        FeastRank.National => GreenLight,
        FeastRank.Marian => BlueLight,
        FeastRank.Minor => AmberLight,
        _ => GoldLight,
    };

    public static SolidColorBrush RankBorder(FeastRank rank) => rank switch
    {
        FeastRank.Major => CrimsonBorder,
        FeastRank.National => GreenBorder,
        FeastRank.Marian => BlueBorder,
        FeastRank.Minor => AmberBorder,
        _ => GoldBorder,
    };

    public static SolidColorBrush HeroPillBackground(FeastRank rank) => rank switch
    {
        FeastRank.Major => CrimsonLight,
        FeastRank.National => GreenLight,
        FeastRank.Marian => BlueLight,
        FeastRank.Minor => AmberLight,
        _ => GoldLight,
    };

    public static SolidColorBrush HeroPillForeground(FeastRank rank) => rank switch
    {
        FeastRank.Major => CrimsonDark,
        FeastRank.National => GreenDark,
        FeastRank.Marian => BlueDark,
        FeastRank.Minor => Amber,
        _ => GoldDeep,
    };
}
