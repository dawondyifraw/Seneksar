using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Seneksar.Calendar;

namespace Seneksar;

/// <summary>Themed dialog for daily feast / fast / Synaxarium reminders.</summary>
public partial class RemindersWindow : Window
{
    private readonly AppSettings _settings;
    private readonly EcclesiasticalCalendar _calendar;
    private readonly SynaxariumStore _synaxarium;
    private bool _loading = true;
    private FontFamily _itemFont;

    public event Action<ReminderMessage>? TestReminderRequested;

    public RemindersWindow(AppSettings settings, EcclesiasticalCalendar calendar, SynaxariumStore synaxarium)
    {
        InitializeComponent();
        _settings = settings;
        _calendar = calendar;
        _synaxarium = synaxarium;
        _itemFont = (FontFamily)FindResource("UiFont");
        ApplyLanguage();
    }

    public void ApplyLanguage()
    {
        bool am = Loc.IsAm;
        _loading = true;

        var uiFont = am ? (FontFamily)FindResource("EthiopicFont") : (FontFamily)FindResource("UiFont");
        var displayFont = am ? (FontFamily)FindResource("EthiopicFont") : (FontFamily)FindResource("DisplayFont");
        _itemFont = uiFont;

        Title = Loc.T("Reminders", "ማስታወሻዎች");
        HeaderTitle.Text = Loc.T("Reminders", "ማስታወሻዎች");
        HeaderSubtitle.Text = Loc.T("Daily feasts, fasts and Synaxarium — shown as a gentle desktop alert.",
            "የቀኑን በዓል፣ ጾምና ስንክሳር በየቀኑ በትንሽ ገበታ ማሳወቂያ ያሳውቅዎታል።");
        HeaderTitle.FontFamily = displayFont;
        HeaderSubtitle.FontFamily = uiFont;
        CloseButton.ToolTip = Loc.T("Close", "ዝጋ");

        MasterTitle.Text = Loc.T("Daily reminders", "የዕለት ማስታወሻዎች");
        MasterTitle.FontFamily = displayFont;
        MasterSub.Text = Loc.T("When on, Seneksar reminds you while it is running — hidden in the tray or open on the desktop.",
            "ሲበራ ስንክሳር በትሪ ውስጥ ተደብቆ ቢሆንም ወይም በገበታው ላይ ቢከፈትም ያሳውቅዎታል።");
        MasterSub.FontFamily = uiFont;

        MorningTitle.Text = Loc.T("Morning summary", "የጠዋት ማጠቃለያ");
        MorningTitle.FontFamily = displayFont;
        MorningDesc.Text = Loc.T("Today's feasts, fasting rule, monthly commemoration and the first Synaxarium commemoration.",
            "የዛሬን በዓላት፣ የጾም ሥርዓት፣ ወርሃዊ በዓልና የመጀመሪያውን የስንክሳር ማስታወሻ ያካትታል።");
        MorningDesc.FontFamily = uiFont;
        MorningAtLabel.Text = Loc.T("At", "ሰዓት");
        MorningAtLabel.FontFamily = uiFont;

        EveTitle.Text = Loc.T("Evening reminder", "የምሽት ማስታወሻ");
        EveTitle.FontFamily = displayFont;
        EveDesc.Text = Loc.T("Tomorrow's feasts, and a heads-up when a fast is about to begin.",
            "የነገን በዓላት እና ጾም ሊጀመር ሲሆን አስቀድሞ ያሳውቃል።");
        EveDesc.FontFamily = uiFont;
        EveAtLabel.Text = Loc.T("At", "ሰዓት");
        EveAtLabel.FontFamily = uiFont;
        EveWeeklyToggle.Content = Loc.T("Include weekly Wednesday & Friday fasts", "የረቡዕና የዓርብን የሳምንት ጾም አካትት");
        EveWeeklyToggle.FontFamily = uiFont;

        Footnote.Text = Loc.T("Alerts appear in the corner of the screen and never interrupt what you are doing.",
            "ማሳወቂያዎቹ በገበታው ጥግ ላይ ይታያሉ፤ ሥራዎን አያቋርጡም።");
        Footnote.FontFamily = uiFont;
        TestButton.Content = Loc.T("Send a test alert", "የሙከራ ማሳወቂያ ላክ");
        TestButton.FontFamily = uiFont;
        TestButton.FontSize = am ? 12.5 : 12;
        DoneButton.Content = Loc.T("Done", "ተጠናቀቀ");
        DoneButton.FontFamily = uiFont;
        DoneButton.FontSize = am ? 12.5 : 12;

        var itemStyle = new Style(typeof(ComboBoxItem), (Style)FindResource("ThemedComboBoxItemStyle"));
        itemStyle.Setters.Add(new Setter(FontFamilyProperty, uiFont));

        PopulateTimeBoxes(MorningHourBox, MorningMinuteBox, itemStyle, uiFont);
        PopulateTimeBoxes(EveHourBox, EveMinuteBox, itemStyle, uiFont);

        MasterToggle.IsChecked = _settings.RemindersEnabled;
        MorningToggle.IsChecked = _settings.MorningEnabled;
        EveToggle.IsChecked = _settings.EveRemindersEnabled;
        EveWeeklyToggle.IsChecked = _settings.EveIncludeWeekly;

        MorningHourBox.SelectedIndex = _settings.MorningHour;
        MorningMinuteBox.SelectedIndex = _settings.MorningMinute;
        EveHourBox.SelectedIndex = _settings.EveHour;
        EveMinuteBox.SelectedIndex = _settings.EveMinute;

        _loading = false;
        UpdatePreviews();
        UpdateEnabledState();
    }

    private void PopulateTimeBoxes(ComboBox hourBox, ComboBox minuteBox, Style itemStyle, FontFamily font)
    {
        hourBox.Items.Clear();
        minuteBox.Items.Clear();
        for (int h = 0; h < 24; h++) hourBox.Items.Add(Loc.Time12(h, 0));
        for (int m = 0; m < 60; m++) minuteBox.Items.Add(Loc.MinuteLabel(m));

        foreach (var box in new[] { hourBox, minuteBox })
        {
            box.ItemContainerStyle = itemStyle;
            box.FontFamily = font;
            box.FontSize = Loc.IsAm ? 12.5 : 12.5;
        }
    }

    private void UpdatePreviews()
    {
        MorningPreview.Text = Loc.Time12(_settings.MorningHour, _settings.MorningMinute);
        EvePreview.Text = Loc.Time12(_settings.EveHour, _settings.EveMinute);
        MorningPreview.FontFamily = _itemFont;
        EvePreview.FontFamily = _itemFont;
        MorningPreview.FontSize = Loc.IsAm ? 13.5 : 12.5;
        EvePreview.FontSize = Loc.IsAm ? 13.5 : 12.5;
    }

    private void UpdateEnabledState()
    {
        bool master = _settings.RemindersEnabled;
        MorningToggle.IsEnabled = master;
        EveToggle.IsEnabled = master;
        MorningCard.Opacity = master ? 1 : 0.58;
        EveningCard.Opacity = master ? 1 : 0.58;

        bool morning = master && _settings.MorningEnabled;
        bool eve = master && _settings.EveRemindersEnabled;
        MorningHourBox.IsEnabled = MorningMinuteBox.IsEnabled = morning;
        EveHourBox.IsEnabled = EveMinuteBox.IsEnabled = eve;
        EveWeeklyToggle.IsEnabled = eve;
    }

    private void Setting_Changed(object sender, RoutedEventArgs e)
    {
        if (_loading) return;
        _settings.RemindersEnabled = MasterToggle.IsChecked == true;
        _settings.MorningEnabled = MorningToggle.IsChecked == true;
        _settings.EveRemindersEnabled = EveToggle.IsChecked == true;
        _settings.EveIncludeWeekly = EveWeeklyToggle.IsChecked == true;
        SettingsStore.Save(_settings);
        UpdateEnabledState();
    }

    private void Time_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_loading) return;
        if (MorningHourBox.SelectedIndex < 0 || MorningMinuteBox.SelectedIndex < 0 ||
            EveHourBox.SelectedIndex < 0 || EveMinuteBox.SelectedIndex < 0) return;

        _settings.MorningHour = MorningHourBox.SelectedIndex;
        _settings.MorningMinute = MorningMinuteBox.SelectedIndex;
        _settings.EveHour = EveHourBox.SelectedIndex;
        _settings.EveMinute = EveMinuteBox.SelectedIndex;
        _settings.Normalize();
        SettingsStore.Save(_settings);
        UpdatePreviews();
    }

    private void TestButton_Click(object sender, RoutedEventArgs e)
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        TestReminderRequested?.Invoke(ReminderPlanner.BuildTest(today, _calendar, _synaxarium));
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
