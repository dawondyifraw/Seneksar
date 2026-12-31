using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Seneksar.Ui;

namespace Seneksar;

/// <summary>Themed "About &amp; sources" window with art and data credits.</summary>
public partial class AboutWindow : Window
{
    private const string ArtUrl = "https://commons.wikimedia.org/wiki/File:Ethiopian_-_Triptych,_Icon_of_the_Virgin_Mary_-_2002.3_-_Detroit_Institute_of_Arts.jpg";
    private const string AtronsUrl = "https://atrons.et/senkessar";
    private const string DataTwinLabsUrl = "https://datatwinlabs.com";

    private readonly string _version = typeof(AboutWindow).Assembly.GetName().Version?.ToString(3) ?? "1.2.0";

    public AboutWindow()
    {
        InitializeComponent();
        ApplyLanguage();
    }

    public void ApplyLanguage()
    {
        bool am = Loc.IsAm;
        var uiFont = am ? (FontFamily)FindResource("EthiopicFont") : (FontFamily)FindResource("UiFont");
        var displayFont = am ? (FontFamily)FindResource("EthiopicFont") : (FontFamily)FindResource("DisplayFont");

        Title = Loc.T("About Seneksar", "ስለ ስንክሳር");
        HeaderTitle.Text = Loc.T("About & sources", "ስለ መተግበሪያውና ምንጮች");
        HeaderTitle.FontFamily = displayFont;
        HeaderSubtitle.Text = Loc.T("Seneksar — Ethiopian Orthodox Tewahedo Calendar", "ስንክሳር — የኢትዮጵያ ኦርቶዶክስ ተዋሕዶ ዘመን መቁጠሪያ");
        HeaderSubtitle.FontFamily = uiFont;
        CloseButton.ToolTip = Loc.T("Close", "ዝጋ");

        AppName.Text = Loc.T("Seneksar", "ስንክሳር");
        AppName.FontFamily = displayFont;
        AppNameAm.Text = Loc.T("Ethiopian Orthodox Tewahedo Calendar", "የኢትዮጵያ ኦርቶዶክስ ተዋሕዶ ዘመን መቁጠሪያ");
        AppNameAm.FontFamily = uiFont;
        AppNameAm.FontSize = am ? 13.5 : 16;
        VersionText.Text = am
            ? "ስሪት ፩.፩ · የዊንዶውስ የገበታ መግብር"
            : $"Version {_version}  ·  Windows desktop widget";
        VersionText.FontFamily = uiFont;
        SummaryText.Text = Loc.T(
            "A lightweight calendar and desktop widget for the Ethiopian Orthodox Tewahedo Church: dual Ethiopian and Gregorian dates, feasts and fasting seasons computed from the Bahire Hasab, monthly commemorations and the daily Synaxarium. Fully bilingual in English and Amharic.",
            "ለኢትዮጵያ ኦርቶዶክስ ተዋሕዶ ቤተ ክርስቲያን ቀላል የቀን መቁጠሪያና የገበታ መግብር፦ የኢትዮጵያና የግሪጎርያን ቀናት፣ በባሕረ ሐሳብ የሚሰሉ በዓላትና የጾም ወቅቶች፣ ወርሃዊ በዓላትና የዕለት ስንክሳር። ሙሉ በሙሉ በአማርኛና በእንግሊዝኛ ይገኛል።");
        SummaryText.FontFamily = uiFont;
        SummaryText.FontSize = am ? 12.5 : 12;
        SummaryText.LineHeight = am ? 20 : 19;

        CreditsTitle.Text = Loc.T("Art & data sources", "የሥዕልና የመረጃ ምንጮች");
        CreditsTitle.FontFamily = displayFont;

        CreditsPanel.Children.Clear();
        if (am)
        {
            AddCredit(
                "ገንቢ — ዳታትዊን ላብስ (DataTwinLabs)",
                "በዳንኤል ወንድይፍራው ለዳታትዊን ላብስ የተሰራ። https://datatwinlabs.com",
                "datatwinlabs.com  ↗", DataTwinLabsUrl, uiFont, displayFont);
            AddCredit(
                "የአዶና የገበታ ሥዕል — ቅድስት ድንግል ማርያም ከክርስቶስ ሕፃን ጋር",
                "የኢትዮጵያ ሥዕል (ትሪፕቲክ)፣ ዲትሮይት የሥንደ ጥበብ ተቋም፣ የሕዝብ ርስት ሥዕል። ሥዕሉ ሳይቀየር እንደ አዶና የገጽታ ሥዕል አገልግሏል።",
                "በWikimedia Commons ይመልከቱ  ↗", ArtUrl, uiFont, displayFont);
            AddCredit(
                "የስንክሳር ርዕሶች — Atrons.et",
                "የዕለታዊ ስንክሳር ርዕሶች በአማርኛ፣ በግዕዝና በእንግሊዝኛ ከAtrons.et የተወሰዱ ናቸው። ሙሉ ንባባት በነሱ ድረ-ገጽ ይከፈታሉ፤ በመተግበሪያው ውስጥ አልተቀዱም።",
                "Atrons.et ይክፈቱ  ↗", AtronsUrl, uiFont, displayFont);
            AddCredit(
                "የበዓላትና የጾማት ሥሌት — ባሕረ ሐሳብ",
                "የተንቀሳቃሽ በዓላት (ፋሲካ፣ ዓቢይ ጾም፣ ዕርገት፣ ጰራቅሊጦስ፣ ጾመ ሐዋርያት…) ቀናት በባሕረ ሐሳብ ሥርዓት ይሰላሉ፤ ቋሚ በዓላት በኢትዮጵያ ዘመን መቁጠሪያ ይወሰናሉ።",
                null, null, uiFont, displayFont);
            AddCredit(
                "ፊደላት — Inter፣ Space Grotesk እና Noto Sans Ethiopic",
                "Inter እና Space Grotesk ለላቲን ጽሕፈት፣ Noto Sans Ethiopic ደግሞ ለግዕዝና ለአማርኛ ያገለግላሉ። ሦስቱም በSIL Open Font License ሥር የሚሰራጩ ነፃ ፊደላት ናቸው፤ በመተግበሪያው ውስጥ ተካተዋል።",
                null, null, uiFont, displayFont);
            FooterText.Text = "የተሰራው በ.NET 10 እና WPF · ሁሉም ስሌቶች በዚህ መሣሪያ ላይ ይከናወናሉ።";
            DoneButton.Content = "ዝጋ";
        }
        else
        {
            AddCredit(
                "Developer — DataTwinLabs",
                "Built by Daniel Wondyifraw for DataTwinLabs. https://datatwinlabs.com",
                "datatwinlabs.com  ↗", DataTwinLabsUrl, uiFont, displayFont);
            AddCredit(
                "Icon & hero art — Our Lady Mary with the Christ Child",
                "Ethiopian triptych, Detroit Institute of Arts, public-domain artwork. The image is used unaltered as the app icon and hero art.",
                "View on Wikimedia Commons  ↗", ArtUrl, uiFont, displayFont);
            AddCredit(
                "Synaxarium titles — Atrons.et",
                "Daily Synaxarium titles in Amharic, Ge'ez and English are taken from Atrons.et. Full readings open on their website and are not mirrored in the app.",
                "Open Atrons.et  ↗", AtronsUrl, uiFont, displayFont);
            AddCredit(
                "Feasts & fasts — Bahire Hasab",
                "Movable feasts (Fasika, Great Lent, Erget, Pentecost, Apostles' fast…) are computed with the traditional Bahire Hasab reckoning; fixed feasts follow the Ethiopian calendar.",
                null, null, uiFont, displayFont);
            AddCredit(
                "Typefaces — Inter, Space Grotesk & Noto Sans Ethiopic",
                "Inter and Space Grotesk set the Latin interface and display type; Noto Sans Ethiopic sets Ge'ez and Amharic. All three are free typefaces distributed under the SIL Open Font License and embedded in the app.",
                null, null, uiFont, displayFont);
            FooterText.Text = "Built with .NET 10 and WPF  ·  every calculation happens locally on this device.";
            DoneButton.Content = "Close";
        }

        FooterText.FontFamily = uiFont;
        DoneButton.FontFamily = uiFont;
        DoneButton.FontSize = am ? 12.5 : 12;
    }

    private void AddCredit(string title, string body, string? linkText, string? url, FontFamily uiFont, FontFamily displayFont)
    {
        // Quiet divider row between credit entries.
        var card = new Border
        {
            Background = Brushes.Transparent,
            BorderBrush = Pal.RuleSoft,
            BorderThickness = new Thickness(0, 0, 0, 1),
            CornerRadius = new CornerRadius(0),
            Padding = new Thickness(0, 0, 0, 11),
            Margin = new Thickness(0, 0, 0, 11),
        };
        var sp = new StackPanel();
        sp.Children.Add(new TextBlock
        {
            Text = title,
            FontFamily = displayFont,
            FontSize = Loc.IsAm ? 13.5 : 12.5,
            FontWeight = FontWeights.Bold,
            Foreground = Pal.Ink,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = Loc.IsAm ? 21 : 18,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
        });
        var bodyText = new TextBlock
        {
            Text = body,
            FontFamily = uiFont,
            FontSize = Loc.IsAm ? 12 : 11.5,
            Foreground = Pal.BodyInk,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = Loc.IsAm ? 19 : 17,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            Margin = new Thickness(0, 3, 0, 0),
        };
        sp.Children.Add(bodyText);

        if (linkText is not null && url is not null)
        {
            var link = new Button
            {
                Content = linkText,
                Style = (Style)FindResource("LinkButtonStyle"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(-2, 4, 0, 0),
                FontFamily = uiFont,
                FontSize = Loc.IsAm ? 11.5 : 11.5,
            };
            link.Click += (_, _) => OpenUrl(url);
            sp.Children.Add(link);
        }

        card.Child = sp;
        CreditsPanel.Children.Add(card);
    }

    private void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // A missing browser should never crash the About window.
        }
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); }
            catch (InvalidOperationException) { }
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }
}
