using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shell;
using System.Windows.Threading;
using Seneksar.Calendar;
using Seneksar.Ui;
using Forms = System.Windows.Forms;

namespace Seneksar;

public partial class MainWindow : Window
{
    private const double FullMinWidth = 1120;
    private const double FullMinHeight = 720;
    private const double CompactWidth = 450;
    private const double CompactHeight = 780;
    private const double SidebarWidth = 440;

    private static readonly DateOnly MinDate = new(1900, 1, 1);
    private static readonly DateOnly MaxDate = new(2200, 12, 31);

    private static readonly Dictionary<string, string> FastShortNames = new()
    {
        ["abiy"] = "Great Lent",
        ["nineveh"] = "Fast of Nineveh",
        ["hawaryat"] = "Apostles' Fast",
        ["filseta"] = "Filseta Fast",
        ["nebiyat"] = "Tsome Nebiyat",
        ["gahad-timket"] = "Gahad (Ketera)",
    };

    private static readonly Regex SaintPattern = new(@"\bst\.?\s+", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly EcclesiasticalCalendar _calendar = new();
    private readonly SynaxariumStore _synaxarium = SynaxariumStore.Load();
    private readonly AppSettings _settings;
    private readonly TrayIcon _tray;
    private readonly DispatcherTimer _rolloverTimer = new() { Interval = TimeSpan.FromSeconds(30) };
    private readonly FontFamily _displayFont;
    private readonly FontFamily _uiFont;
    private readonly FontFamily _ethiopicFont;

    private readonly Dictionary<DateOnly, CellVisual> _cells = new();

    private DateOnly _today;
    private DateOnly _selectedDate;
    private int _displayedYear;
    private int _displayedMonth;
    private int _tabIndex;
    private bool _compact;
    private bool _topmost;
    private bool _reallyExit;
    private bool _ready;
    private bool _chipsUpdating;
    private double _fullMinWidth = FullMinWidth;
    private double _fullMinHeight = FullMinHeight;
    private Rect _fullRestoreBounds;
    private Rect _compactWorkArea;

    private int _searchIndexYear = -1;
    private List<SearchItem> _searchIndex = new();
    private List<UpcomingEvent> _upcoming = new();
    private DateOnly _upcomingFor;
    private bool _upcomingBuilt;

    private RemindersWindow? _remindersWindow;
    private AboutWindow? _aboutWindow;
    private ReminderToast? _activeToast;
    private readonly Queue<ReminderMessage> _toastQueue = new();

    private sealed class CellVisual
    {
        public required Border Root { get; init; }
        public required Border Marker { get; init; }
        public required DateOnly Date { get; init; }
        public required DayInfo Info { get; init; }
        public bool Hover { get; set; }
    }

    private sealed record SearchItem(
        DateOnly Date, EthiopianDate Ethiopian, string TitleEn, string TitleAm,
        bool IsFeast, FeastRank? Rank, string Haystack);

    public MainWindow()
    {
        InitializeComponent();

        _displayFont = (FontFamily)FindResource("DisplayFont");
        _uiFont = (FontFamily)FindResource("UiFont");
        _ethiopicFont = (FontFamily)FindResource("EthiopicFont");

        _settings = SettingsStore.Load();
        _settings.Normalize();
        Loc.SetLanguage(_settings.Language, notify: false);
        _topmost = _settings.Topmost;

        _today = DateOnly.FromDateTime(DateTime.Today);
        var todayEth = EthiopianDate.FromGregorian(_today);
        _displayedYear = todayEth.Year;
        _displayedMonth = todayEth.Month;
        _selectedDate = _today;

        ConfigureInitialBounds();

        _tray = new TrayIcon();
        _tray.OpenRequested += ShowAndActivate;
        _tray.TodayRequested += () => { GoToToday(); ShowAndActivate(); };
        _tray.ToggleCompactRequested += ToggleCompactFromTray;
        _tray.ToggleTopmostRequested += () => SetTopmost(!_topmost);
        _tray.ToggleStartupRequested += ToggleStartup;
        _tray.RemindersRequested += OpenRemindersFromTray;
        _tray.LanguageRequested += SetLanguage;
        _tray.ExitRequested += ExitApplication;

        Topmost = _topmost;
        Loc.Changed += OnLanguageChanged;

        ApplyLanguage();

        _ready = true;

        if (_settings.Compact)
            EnterCompactMode(saveBounds: false);
        else
            UpdateSidebar(scrollTop: true);

        UpdateTrayState();

        SystemParameters.StaticPropertyChanged += OnSystemParametersChanged;
        _rolloverTimer.Tick += (_, _) => OnTimerTick();
        _rolloverTimer.Start();

        Loaded += (_, _) =>
        {
            EnsureOnScreen();
            if (_compact) ReanchorCompact(force: true);
            CheckReminders();
        };
    }

    // =====================================================================
    // Language
    // =====================================================================

    private void SetLanguage(string code)
    {
        if (Loc.NormalizeLanguage(code) == Loc.Language) return;
        Loc.SetLanguage(code);
    }

    private void LangButton_Click(object sender, RoutedEventArgs e)
    {
        SetLanguage(Loc.IsAm ? Loc.English : Loc.Amharic);
    }

    private void OnLanguageChanged()
    {
        _settings.Language = Loc.Language;
        SettingsStore.Save(_settings);
        _upcomingBuilt = false;
        ApplyLanguage();
        UpdateTrayState();
    }

    /// <summary>Applies the current language to every visible label, tooltip and generated view.</summary>
    private void ApplyLanguage()
    {
        bool am = Loc.IsAm;
        Title = Loc.T("Seneksar — Ethiopian Orthodox Tewahedo Calendar", "ስንክሳር — የኢትዮጵያ ኦርቶዶክስ ተዋሕዶ ዘመን መቁጠሪያ");

        HeaderTitle.Text = Loc.T("Seneksar", "ስንክሳር");
        HeaderTitle.FontFamily = am ? _ethiopicFont : _displayFont;
        HeaderSubtitle.Text = Loc.T("Ethiopian Orthodox Tewahedo Calendar", "የኢትዮጵያ ኦርቶዶክስ ተዋሕዶ ዘመን መቁጠሪያ");
        HeaderSubtitle.FontFamily = am ? _ethiopicFont : _uiFont;
        SectionKicker.Text = Loc.T("The month", "ወር");
        SectionKicker.FontFamily = am ? _ethiopicFont : _uiFont;
        SectionKicker.FontSize = am ? 11 : 9.5;

        LangButton.Content = Loc.T("አማ", "EN");
        LangButton.ToolTip = Loc.T("Switch to Amharic (አማርኛ)", "ወደ እንግሊዝኛ ቀይር (English)");
        LangButton.FontFamily = am ? _ethiopicFont : _uiFont;
        RemindersButton.Content = Loc.T("Reminders", "ማስታወሻ");
        RemindersButton.ToolTip = Loc.T("Reminders — daily feast, fast and Synaxarium alerts", "ማስታወሻዎች — የቀኑ በዓል፣ ጾምና ስንክሳር ማሳወቂያ");
        RemindersButton.FontFamily = am ? _ethiopicFont : _uiFont;
        RemindersButton.FontSize = am ? 12.5 : 12;
        CompactButton.FontFamily = am ? _ethiopicFont : _uiFont;
        CompactButton.FontSize = am ? 12.5 : 12;
        PinButton.FontFamily = am ? _ethiopicFont : _uiFont;
        PinButton.FontSize = am ? 12.5 : 12;
        MinButton.ToolTip = Loc.T("Minimize", "አሳንስ");
        CloseButton.ToolTip = Loc.T("Hide to the notification area (exit from the tray menu)", "ወደ ማሳወቂያ አካባቢ ደብቅ (ከትሪ ምናሌ ውጣ)");

        TodayButton.Content = Loc.T("Today", "ዛሬ");
        TodayButton.FontFamily = am ? _ethiopicFont : _uiFont;
        TodayButton.ToolTip = Loc.T("Jump to today", "ወደ ዛሬ ሂድ");
        PrevDayButton.ToolTip = Loc.T("Previous day", "ቀዳሚ ቀን");
        NextDayButton.ToolTip = Loc.T("Next day", "ቀጣይ ቀን");
        PrevYearButton.ToolTip = Loc.T("Previous year", "ቀዳሚ ዓመት");
        PrevMonthButton.ToolTip = Loc.T("Previous month", "ቀዳሚ ወር");
        NextMonthButton.ToolTip = Loc.T("Next month", "ቀጣይ ወር");
        NextYearButton.ToolTip = Loc.T("Next year", "ቀጣይ ዓመት");

        DayTab.Content = Loc.T("Day", "ዕለት");
        UpcomingTab.Content = Loc.T("Upcoming", "መጪዎች");
        SearchTab.Content = Loc.T("Search", "ፍለጋ");
        DayTab.FontFamily = UpcomingTab.FontFamily = SearchTab.FontFamily = am ? _ethiopicFont : _uiFont;
        DayTab.FontSize = UpcomingTab.FontSize = SearchTab.FontSize = am ? 13.5 : 12.5;

        SearchHint.Text = Loc.T("Search saints, feasts, synaxarium…", "ቅዱሳን፣ በዓላት፣ ስንክሳር ይፈልጉ…");
        SearchHint.FontFamily = am ? _ethiopicFont : _uiFont;
        SearchBox.FontFamily = am ? _ethiopicFont : _uiFont;
        FooterDevCredit.Text = Loc.T(
            "Developed by Daniel Wondyifraw · DataTwinLabs — datatwinlabs.com",
            "የተዘጋጀው በዳንኤል ወንድይፍራው · DataTwinLabs — datatwinlabs.com");
        FooterDevCredit.FontFamily = am ? _ethiopicFont : _uiFont;
        FooterCredit.Text = Loc.T("Synaxarium titles: Atrons.et  ·  Computus: Bahire Hasab", "የስንክሳር ርዕሶች፦ Atrons.et  ·  ሥሌት፦ ባሕረ ሐሳብ");
        FooterCredit.FontFamily = am ? _ethiopicFont : _uiFont;
        AboutButton.Content = Loc.T("About & sources", "ስለ መተግበሪያውና ምንጮች");
        AboutButton.FontFamily = am ? _ethiopicFont : _uiFont;
        AboutButton.FontSize = am ? 11.5 : 11.5;

        HeroArtFrame.ToolTip = Loc.T(
            "Our Lady Mary with the Christ Child — Ethiopian triptych, Detroit Institute of Arts (public domain)",
            "ቅድስት ድንግል ማርያም ከክርስቶስ ሕፃን ጋር — የኢትዮጵያ ሥዕል፣ ዲትሮይት የሥንደ ጥበብ ተቋም (የሕዝብ ርስት)");

        UpdatePinUi();
        UpdateCaptionButtons();
        ApplyCompactLayout();

        BuildWeekdayHeader();
        BuildMonthChips();
        BuildLegend();
        UpdateChrome();
        UpdateHeaderToday();
        BuildCalendarGrid();
        UpdateSidebar(scrollTop: false);

        if (_remindersWindow is { IsLoaded: true }) _remindersWindow.ApplyLanguage();
        if (_aboutWindow is { IsLoaded: true }) _aboutWindow.ApplyLanguage();
        _activeToast?.ApplyLanguage();
        _tray.ApplyLanguage();
    }

    private void ApplyCompactLayout()
    {
        bool am = Loc.IsAm;
        CalendarTablet.Visibility = _compact ? Visibility.Collapsed : Visibility.Visible;
        // In compact mode the month panel must collapse completely, otherwise it
        // keeps its star width and leaves a blank slab beside the widget.
        MainColumn.Width = _compact ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
        GapColumn.Width = _compact ? new GridLength(0) : new GridLength(28);
        SidebarColumn.Width = _compact ? new GridLength(1, GridUnitType.Star) : new GridLength(SidebarWidth);
        BodyGrid.Margin = _compact ? new Thickness(12, 10, 12, 10) : new Thickness(24, 20, 24, 20);
        HeaderRow.Height = new GridLength(_compact ? 64 : 84);
        HeaderContentGrid.Margin = _compact ? new Thickness(14, 0, 10, 0) : new Thickness(24, 0, 18, 0);
        HeaderEmblemRing.Width = _compact ? 38 : 48;
        HeaderEmblemRing.Height = _compact ? 42 : 52;
        HeaderEmblemRing.Padding = _compact ? new Thickness(2) : new Thickness(3);
        SidebarCard.Padding = _compact ? new Thickness(16, 14, 16, 12) : new Thickness(22, 18, 22, 14);
        HeaderSubtitle.Visibility = _compact ? Visibility.Collapsed : Visibility.Visible;
        HeaderTodayPill.Visibility = _compact ? Visibility.Collapsed : Visibility.Visible;
        PinButton.Visibility = _compact ? Visibility.Collapsed : Visibility.Visible;
        MaxButton.Visibility = _compact ? Visibility.Collapsed : Visibility.Visible;
        LangButton.Visibility = _compact ? Visibility.Collapsed : Visibility.Visible;
        RemindersButton.Visibility = _compact ? Visibility.Collapsed : Visibility.Visible;
        HeaderSeparator.Visibility = _compact ? Visibility.Collapsed : Visibility.Visible;
        HeroArtFrame.Width = _compact ? 100 : 112;
        HeroArtFrame.Height = _compact ? 128 : 142;

        HeaderTitle.FontSize = _compact ? (am ? 22 : 24) : (am ? 26 : 28);
        HeaderSubtitle.FontSize = am ? 11 : 10.5;
        HeaderSubtitle.Margin = am ? new Thickness(1, 4, 0, 0) : new Thickness(1, 2, 0, 0);

        CompactButton.Content = _compact ? Loc.T("Full", "ሙሉ") : Loc.T("Widget", "አነስተኛ");
        CompactButton.ToolTip = _compact
            ? Loc.T("Return to the full calendar", "ወደ ሙሉ የቀን መቁጠሪያ ተመለስ")
            : Loc.T("Switch to the compact desktop widget", "ወደ አነስተኛው የገበታ መግብር ቀይር");
    }

    // =====================================================================
    // Window bounds, mode (full / compact) and persistence
    // =====================================================================

    private void ConfigureInitialBounds()
    {
        var wa = SystemParameters.WorkArea;
        _fullMinWidth = Math.Min(FullMinWidth, Math.Max(520, wa.Width - 16));
        _fullMinHeight = Math.Min(FullMinHeight, Math.Max(480, wa.Height - 16));
        MinWidth = _fullMinWidth;
        MinHeight = _fullMinHeight;

        Rect rect;
        if (_settings.FullWidth is double w && _settings.FullHeight is double h &&
            _settings.FullLeft is double l && _settings.FullTop is double t && w >= 300 && h >= 300)
        {
            rect = new Rect(l, t, w, h);
        }
        else
        {
            double dw = Math.Min(1280, Math.Max(_fullMinWidth, wa.Width - 24));
            double dh = Math.Min(880, Math.Max(_fullMinHeight, wa.Height - 28));
            rect = new Rect(wa.Left + (wa.Width - dw) / 2, wa.Top + (wa.Height - dh) / 2, dw, dh);
        }

        _fullRestoreBounds = ClampToWorkArea(rect);
        WindowStartupLocation = WindowStartupLocation.Manual;
        Left = _fullRestoreBounds.Left;
        Top = _fullRestoreBounds.Top;
        Width = _fullRestoreBounds.Width;
        Height = _fullRestoreBounds.Height;
    }

    private Rect ClampToWorkArea(Rect rect)
    {
        var wa = SystemParameters.WorkArea;
        double maxW = Math.Max(_fullMinWidth, wa.Width - 8);
        double maxH = Math.Max(_fullMinHeight, wa.Height - 8);
        double width = Math.Clamp(rect.Width, _fullMinWidth, maxW);
        double height = Math.Clamp(rect.Height, _fullMinHeight, maxH);
        double left = Math.Clamp(rect.Left, wa.Left, Math.Max(wa.Left, wa.Right - width));
        double top = Math.Clamp(rect.Top, wa.Top, Math.Max(wa.Top, wa.Bottom - height));
        return new Rect(left, top, width, height);
    }

    /// <summary>Work area of the monitor currently hosting the window, in device-independent units.</summary>
    private Rect GetWorkAreaDip()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return SystemParameters.WorkArea;
            var screen = Forms.Screen.FromHandle(hwnd);
            var wa = screen.WorkingArea;
            var dpi = VisualTreeHelper.GetDpi(this);
            return new Rect(wa.Left / dpi.DpiScaleX, wa.Top / dpi.DpiScaleY, wa.Width / dpi.DpiScaleX, wa.Height / dpi.DpiScaleY);
        }
        catch
        {
            return SystemParameters.WorkArea;
        }
    }

    /// <summary>Target rectangle for the compact widget: pinned to the top-right of the current monitor.</summary>
    private Rect ComputeCompactRect()
    {
        var wa = GetWorkAreaDip();
        double width = Math.Min(CompactWidth, Math.Max(340, wa.Width - 12));
        double height = Math.Min(CompactHeight, Math.Max(460, wa.Height - 12));
        double left = wa.Right - width - 14;
        if (left < wa.Left + 6) left = wa.Left + Math.Max(0, (wa.Width - width) / 2);
        double top = wa.Top + 16;
        return new Rect(left, top, width, height);
    }

    private Rect CurrentFullRect()
    {
        if (WindowState == WindowState.Normal) return new Rect(Left, Top, Width, Height);
        var rb = RestoreBounds;
        return !rb.IsEmpty && rb.Width > 0 && rb.Height > 0 ? rb : _fullRestoreBounds;
    }

    private void StoreFullBounds(Rect rect)
    {
        _settings.FullLeft = rect.Left;
        _settings.FullTop = rect.Top;
        _settings.FullWidth = rect.Width;
        _settings.FullHeight = rect.Height;
    }

    private void EnsureOnScreen()
    {
        if (_compact || WindowState != WindowState.Normal) return;
        var r = ClampToWorkArea(new Rect(Left, Top, Width, Height));
        if (Math.Abs(r.Left - Left) > 0.5 || Math.Abs(r.Top - Top) > 0.5 ||
            Math.Abs(r.Width - Width) > 0.5 || Math.Abs(r.Height - Height) > 0.5)
        {
            Left = r.Left;
            Top = r.Top;
            Width = r.Width;
            Height = r.Height;
        }
    }

    // ---- Atomic move + resize -------------------------------------------------
    // Setting WPF's Width/Height and then Left/Top causes two separate Win32
    // SetWindowPos calls, so the widget first shrinks in place and then jumps.
    // These helpers move and resize in a single call instead.

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;

    private bool MoveResizeNative(Rect dip)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return false;
        var dpi = VisualTreeHelper.GetDpi(this);
        int x = (int)Math.Round(dip.Left * dpi.DpiScaleX);
        int y = (int)Math.Round(dip.Top * dpi.DpiScaleY);
        int w = (int)Math.Round(dip.Width * dpi.DpiScaleX);
        int h = (int)Math.Round(dip.Height * dpi.DpiScaleY);
        return SetWindowPos(hwnd, IntPtr.Zero, x, y, w, h, SwpNoZOrder | SwpNoActivate);
    }

    private void SyncWpfBounds(Rect dip)
    {
        Width = dip.Width;
        Height = dip.Height;
        if (Math.Abs(Left - dip.Left) > 0.5) Left = dip.Left;
        if (Math.Abs(Top - dip.Top) > 0.5) Top = dip.Top;
    }

    private void ReanchorCompact(bool force)
    {
        if (!_compact || WindowState != WindowState.Normal) return;
        var target = ComputeCompactRect();
        _compactWorkArea = GetWorkAreaDip();
        if (!force &&
            Math.Abs(target.Left - Left) < 1 && Math.Abs(target.Top - Top) < 1 &&
            Math.Abs(target.Width - Width) < 1 && Math.Abs(target.Height - Height) < 1)
            return;
        MoveResizeNative(target);
        SyncWpfBounds(target);
    }

    private bool WorkAreaChanged()
    {
        var wa = GetWorkAreaDip();
        return _compactWorkArea.IsEmpty ||
               Math.Abs(wa.Left - _compactWorkArea.Left) > 0.5 || Math.Abs(wa.Top - _compactWorkArea.Top) > 0.5 ||
               Math.Abs(wa.Width - _compactWorkArea.Width) > 0.5 || Math.Abs(wa.Height - _compactWorkArea.Height) > 0.5;
    }

    private void EnterCompactMode(bool saveBounds)
    {
        if (_compact) return;

        if (saveBounds)
        {
            _fullRestoreBounds = ClampToWorkArea(CurrentFullRect());
            StoreFullBounds(_fullRestoreBounds);
        }

        if (WindowState != WindowState.Normal) WindowState = WindowState.Normal;

        // Relax the full-mode minimums without resizing, then move + resize in one
        // atomic Win32 call so the widget never shrinks in place on the left.
        MinWidth = 0;
        MinHeight = 0;
        var target = ComputeCompactRect();
        MoveResizeNative(target);

        _compact = true;
        MaxWidth = CompactWidth;
        MaxHeight = CompactHeight;
        ResizeMode = ResizeMode.NoResize;
        var chrome = WindowChrome.GetWindowChrome(this);
        if (chrome is not null) chrome.ResizeBorderThickness = new Thickness(0);

        ApplyCompactLayout();
        SyncWpfBounds(target);
        UpdateLayout();
        ReanchorCompact(force: true);

        _settings.Compact = true;
        SettingsStore.Save(_settings);
        UpdateTrayState();
    }

    private void ExitCompactMode()
    {
        if (!_compact) return;

        if (WindowState != WindowState.Normal) WindowState = WindowState.Normal;

        // Lift the compact maximums first (no resize happens), then restore the
        // full rectangle in a single move + resize call.
        MaxWidth = double.PositiveInfinity;
        MaxHeight = double.PositiveInfinity;
        var target = ClampToWorkArea(_fullRestoreBounds);
        MoveResizeNative(target);

        _compact = false;
        MinWidth = _fullMinWidth;
        MinHeight = _fullMinHeight;
        ResizeMode = ResizeMode.CanResize;
        var chrome = WindowChrome.GetWindowChrome(this);
        if (chrome is not null) chrome.ResizeBorderThickness = new Thickness(6);

        ApplyCompactLayout();
        SyncWpfBounds(target);
        UpdateLayout();

        _settings.Compact = false;
        SettingsStore.Save(_settings);
        UpdateTrayState();
    }

    private void ToggleCompactFromTray()
    {
        if (_compact) ExitCompactMode();
        else EnterCompactMode(saveBounds: true);
        ShowAndActivate();
    }

    private void PersistState()
    {
        if (!_compact)
        {
            var rect = ClampToWorkArea(CurrentFullRect());
            _fullRestoreBounds = rect;
            StoreFullBounds(rect);
        }
        _settings.Topmost = _topmost;
        _settings.Compact = _compact;
        _settings.Language = Loc.Language;
        SettingsStore.Save(_settings);
    }

    private void UpdateTrayState()
    {
        _tray.SetState(_compact, _topmost, StartupManager.IsEnabled());
    }

    private void SetTopmost(bool value)
    {
        _topmost = value;
        Topmost = value;
        UpdatePinUi();
        _settings.Topmost = value;
        SettingsStore.Save(_settings);
        UpdateTrayState();
    }

    private void UpdatePinUi()
    {
        PinButton.Tag = _topmost ? "on" : "off";
        PinButton.Content = Loc.T("On top", "ከላይ");
        PinButton.ToolTip = _topmost
            ? Loc.T("Always on top is on — click to let other windows cover Seneksar", "ሁልጊዜ ከሁሉም በላይ ላይ ነው — ሌሎች መስኮቶች እንዲሸፍኑት ይጫኑ")
            : Loc.T("Keep Seneksar above other windows", "ስንክሳርን ሁልጊዜ ከሌሎች መስኮቶች በላይ ያቆዩ");
    }

    private void UpdateCaptionButtons()
    {
        bool maximized = WindowState == WindowState.Maximized && !_compact;
        MaxButton.Content = maximized ? "❐" : "□";
        MaxButton.ToolTip = maximized ? Loc.T("Restore", "መልስ") : Loc.T("Maximize", "አስፋ");
    }

    private void ToggleStartup()
    {
        bool current = StartupManager.IsEnabled();
        bool target = !current;
        if (!StartupManager.SetEnabled(target))
        {
            target = current;
            ShowInfo(Loc.T(
                    "Seneksar could not change the Windows startup setting.\n\nYou can add it manually under Settings → Apps → Startup, or by placing a shortcut to Seneksar in your Startup folder.",
                    "ስንክሳር የዊንዶውስ መነሻ ቅንብሩን መቀየር አልቻለም።\n\nበቅንብሮች → መተግበሪያዎች → መነሻ ውስጥ በእጅ ማከል ይችላሉ፤ ወይም የስንክሳርን አቋራጭ በመነሻ አቃፊዎ ውስጥ ያስቀምጡ።"),
                Loc.T("Start with Windows", "ከዊንዶውስ ጋር ጀምር"), MessageBoxImage.Warning);
        }
        _tray.SetState(_compact, _topmost, target);
    }

    private void ExitApplication()
    {
        _reallyExit = true;
        _rolloverTimer.Stop();
        SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
        Loc.Changed -= OnLanguageChanged;
        try { _activeToast?.Close(); } catch { }
        try { _remindersWindow?.Close(); } catch { }
        try { _aboutWindow?.Close(); } catch { }
        PersistState();
        _tray.Dispose();
        Close();
        Application.Current.Shutdown();
    }

    /// <summary>
    /// Diagnostic for automated UI checks: renders the live window to a PNG at the
    /// current display scale and exits without touching the saved window bounds.
    /// </summary>
    public void RenderToPng(string path)
    {
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
        {
            try
            {
                UpdateLayout();
                double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
                if (scale <= 0) scale = 1.0;
                var visual = Content as Visual ?? this;
                int pixelW = Math.Max(1, (int)Math.Ceiling(ActualWidth * scale));
                int pixelH = Math.Max(1, (int)Math.Ceiling(ActualHeight * scale));
                var bitmap = new RenderTargetBitmap(pixelW, pixelH, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
                bitmap.Render(visual);
                var encoder = new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using (var stream = File.Create(path)) encoder.Save(stream);
            }
            catch (Exception ex)
            {
                try { File.WriteAllText(path + ".error.txt", ex.ToString()); } catch { }
            }
            finally
            {
                _reallyExit = true;
                _rolloverTimer.Stop();
                Loc.Changed -= OnLanguageChanged;
                try { _tray.Dispose(); } catch { }
                Application.Current.Shutdown();
            }
        }));
    }

    private void ShowAndActivate()
    {
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        if (_compact && WindowState != WindowState.Normal) WindowState = WindowState.Normal;
        Activate();
        Focus();
    }

    private void HideToTray()
    {
        Hide();
        if (!_settings.TrayHintShown)
        {
            _settings.TrayHintShown = true;
            SettingsStore.Save(_settings);
            _tray.ShowBalloon(
                Loc.T("Seneksar is still running", "ስንክሳር አሁንም እየሠራ ነው"),
                Loc.T("Click the tray icon to reopen the calendar, or right-click it for the compact widget, always-on-top, reminders and exit.",
                    "የትሪ አዶውን ጠቅ በማድረግ ቀን መቁጠሪያውን እንደገና ይክፈቱ፤ ወይም ቀኝ ጠቅ በማድረግ አነስተኛ መግብር፣ ከላይ መቆየት፣ ማስታወሻና መውጫ ያገኛሉ።"));
        }
    }

    private void OnSystemParametersChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is not (null or "" or "WorkArea")) return;
        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!_compact) return;
            if (WindowState != WindowState.Normal) return;
            if (WorkAreaChanged()) ReanchorCompact(force: true);
        }), DispatcherPriority.Background);
    }

    // =====================================================================
    // Reminders
    // =====================================================================

    private void RemindersButton_Click(object sender, RoutedEventArgs e) => OpenRemindersDialog();

    private void OpenRemindersFromTray()
    {
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        OpenRemindersDialog();
    }

    private void OpenRemindersDialog()
    {
        if (_remindersWindow is { IsLoaded: true })
        {
            _remindersWindow.Activate();
            return;
        }

        var dialog = new RemindersWindow(_settings, _calendar, _synaxarium) { Owner = this };
        dialog.TestReminderRequested += QueueToast;
        dialog.Closed += (_, _) => _remindersWindow = null;
        _remindersWindow = dialog;
        dialog.Show();
    }

    private void OnTimerTick()
    {
        CheckDateRollover();
        CheckReminders();
        // Only re-anchor when the taskbar / monitor work area changes; a widget the
        // user deliberately dragged elsewhere stays where they put it.
        if (_compact && WindowState == WindowState.Normal && WorkAreaChanged())
            ReanchorCompact(force: true);
    }

    private void CheckReminders()
    {
        if (!_settings.RemindersEnabled) return;
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);

        if (_settings.MorningEnabled &&
            ReminderPlanner.IsDue(_settings.MorningHour, _settings.MorningMinute, now, _settings.LastMorningReminderDate))
        {
            _settings.LastMorningReminderDate = ReminderPlanner.Iso(today);
            SettingsStore.Save(_settings);
            QueueToast(ReminderPlanner.BuildMorning(today, _calendar, _synaxarium));
        }

        if (_settings.EveRemindersEnabled &&
            ReminderPlanner.IsDue(_settings.EveHour, _settings.EveMinute, now, _settings.LastEveReminderDate))
        {
            var message = ReminderPlanner.BuildEve(today, _calendar, _synaxarium, _settings.EveIncludeWeekly);
            _settings.LastEveReminderDate = ReminderPlanner.Iso(today);
            SettingsStore.Save(_settings);
            if (message is not null) QueueToast(message);
        }
    }

    private void QueueToast(ReminderMessage message)
    {
        _toastQueue.Enqueue(message);
        ShowNextToast();
    }

    private void ShowNextToast()
    {
        if (_activeToast is not null) return;
        if (_toastQueue.Count == 0) return;

        var message = _toastQueue.Dequeue();
        var toast = new ReminderToast(message);
        _activeToast = toast;
        toast.OpenRequested += () =>
        {
            ShowAndActivate();
            GoToToday();
        };
        toast.Closed += (_, _) =>
        {
            _activeToast = null;
            ShowNextToast();
        };
        toast.Show();
    }

    // =====================================================================
    // Window chrome and keyboard
    // =====================================================================

    private void HeaderBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            try { DragMove(); }
            catch (InvalidOperationException) { }
        }
    }

    private void ToggleMaximize()
    {
        if (_compact) return;
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void CompactButton_Click(object sender, RoutedEventArgs e)
    {
        if (_compact) ExitCompactMode();
        else EnterCompactMode(saveBounds: true);
        if (_compact) UpdateLayout();
    }

    private void PinButton_Click(object sender, RoutedEventArgs e) => SetTopmost(!_topmost);

    private void MinButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaxButton_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (!_reallyExit)
        {
            e.Cancel = true;
            PersistState();
            HideToTray();
            return;
        }
        _rolloverTimer.Stop();
        SystemParameters.StaticPropertyChanged -= OnSystemParametersChanged;
        Loc.Changed -= OnLanguageChanged;
        PersistState();
        _tray.Dispose();
    }

    private void Window_StateChanged(object? sender, EventArgs e)
    {
        bool maximized = WindowState == WindowState.Maximized && !_compact;
        WindowFrame.Margin = maximized ? new Thickness(7) : new Thickness(0);
        UpdateCaptionButtons();
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        bool typing = Keyboard.FocusedElement is TextBox;

        if (typing)
        {
            if (e.Key == Key.Escape)
            {
                SearchBox.Text = string.Empty;
                e.Handled = true;
            }
            return;
        }

        switch (e.Key)
        {
            case Key.Left:
                SelectDate(_selectedDate.AddDays(-1));
                e.Handled = true;
                break;
            case Key.Right:
                SelectDate(_selectedDate.AddDays(1));
                e.Handled = true;
                break;
            case Key.PageUp:
                GoPrevMonth();
                e.Handled = true;
                break;
            case Key.PageDown:
                GoNextMonth();
                e.Handled = true;
                break;
            case Key.Home:
            case Key.T:
                GoToToday();
                e.Handled = true;
                break;
            case Key.F when Keyboard.Modifiers == ModifierKeys.Control:
                if (SearchTab.IsChecked == true)
                {
                    SearchBox.Focus();
                }
                else
                {
                    SearchTab.IsChecked = true;
                }
                e.Handled = true;
                break;
        }
    }

    // =====================================================================
    // Calendar navigation and grid
    // =====================================================================

    private void GoToToday()
    {
        SelectDate(_today);
    }

    private void TodayButton_Click(object sender, RoutedEventArgs e) => GoToToday();

    private void PrevDayButton_Click(object sender, RoutedEventArgs e) => SelectDate(_selectedDate.AddDays(-1));

    private void NextDayButton_Click(object sender, RoutedEventArgs e) => SelectDate(_selectedDate.AddDays(1));

    private void PrevMonthButton_Click(object sender, RoutedEventArgs e) => GoPrevMonth();

    private void NextMonthButton_Click(object sender, RoutedEventArgs e) => GoNextMonth();

    private void PrevYearButton_Click(object sender, RoutedEventArgs e) => ShiftYear(-1);

    private void NextYearButton_Click(object sender, RoutedEventArgs e) => ShiftYear(1);

    private void GoPrevMonth()
    {
        if (_displayedMonth > 1) NavigateToMonth(_displayedYear, _displayedMonth - 1);
        else NavigateToMonth(_displayedYear - 1, 13);
    }

    private void GoNextMonth()
    {
        if (_displayedMonth < 13) NavigateToMonth(_displayedYear, _displayedMonth + 1);
        else NavigateToMonth(_displayedYear + 1, 1);
    }

    private void ShiftYear(int delta)
    {
        int newYear = _displayedYear + delta;
        if (newYear < 1900 || newYear > 2200) return;
        int day = EthiopianDate.FromGregorian(_selectedDate).Day;
        day = Math.Min(day, CalendarMath.DaysInMonth(newYear, _displayedMonth));
        var preferred = CalendarMath.EthiopianToGregorian(newYear, _displayedMonth, day);
        NavigateToMonth(newYear, _displayedMonth, preferred);
    }

    private static bool IsInMonth(DateOnly date, int year, int month)
    {
        var eth = EthiopianDate.FromGregorian(date);
        return eth.Year == year && eth.Month == month;
    }

    private void NavigateToMonth(int year, int month, DateOnly? preferred = null)
    {
        year = Math.Clamp(year, 1900, 2200);
        month = Math.Clamp(month, 1, 13);
        int days = CalendarMath.DaysInMonth(year, month);

        DateOnly target;
        if (preferred is { } p && IsInMonth(p, year, month) && EthiopianDate.FromGregorian(p).Day <= days)
            target = p;
        else if (IsInMonth(_today, year, month))
            target = _today;
        else
            target = CalendarMath.EthiopianToGregorian(year, month, 1);

        _displayedYear = year;
        _displayedMonth = month;
        _selectedDate = target;
        UpdateChrome();
        BuildCalendarGrid();
        UpdateSidebar(scrollTop: true);
    }

    private void SelectDate(DateOnly date)
    {
        if (date < MinDate) date = MinDate;
        if (date > MaxDate) date = MaxDate;

        var eth = EthiopianDate.FromGregorian(date);
        bool viewChanged = eth.Year != _displayedYear || eth.Month != _displayedMonth;
        if (viewChanged)
        {
            _displayedYear = eth.Year;
            _displayedMonth = eth.Month;
        }
        _selectedDate = date;

        if (viewChanged)
        {
            UpdateChrome();
            BuildCalendarGrid();
        }
        else
        {
            foreach (var cv in _cells.Values) ApplyCellStyle(cv);
        }

        UpdateSidebar(scrollTop: true);
    }

    private void UpdateChrome()
    {
        var month = CalendarMath.MonthInfo(_displayedMonth);
        int days = CalendarMath.DaysInMonth(_displayedYear, _displayedMonth);
        var start = CalendarMath.EthiopianToGregorian(_displayedYear, _displayedMonth, 1);
        var end = CalendarMath.EthiopianToGregorian(_displayedYear, _displayedMonth, days);
        bool am = Loc.IsAm;

        if (am)
        {
            MonthTitleMain.Text = month.NameAm;
            MonthTitleMain.FontFamily = _ethiopicFont;
            MonthTitleMain.FontSize = 32;
            MonthTitleAlt.Text = $"{Loc.Num(days)} ቀን";
            MonthTitleAlt.FontFamily = _ethiopicFont;
            MonthTitleAlt.FontSize = 15;
            MonthTitleAlt.Margin = new Thickness(12, 0, 0, 5);
            MonthSubText.FontFamily = _ethiopicFont;
            MonthSubText.FontSize = 10.5;
            string sa = $"{Loc.GregorianMonthShortAm(start.Month)} {Loc.Num(start.Day)}";
            string ea = $"{Loc.GregorianMonthShortAm(end.Month)} {Loc.Num(end.Day)}";
            MonthSubText.Text = $"{sa} – {ea}፣ {Loc.Num(end.Year)} እ.ኤ.አ.";
        }
        else
        {
            MonthTitleMain.Text = month.NameEn;
            MonthTitleMain.FontFamily = _displayFont;
            MonthTitleMain.FontSize = 34;
            MonthTitleAlt.Text = month.NameAm;
            MonthTitleAlt.FontFamily = _ethiopicFont;
            MonthTitleAlt.FontSize = 18;
            MonthTitleAlt.Margin = new Thickness(12, 0, 0, 4);
            MonthSubText.FontFamily = _uiFont;
            MonthSubText.FontSize = 11;
            string range = start.Year == end.Year
                ? $"{CalendarMath.FormatGregorianShort(start)} – {CalendarMath.FormatGregorianShort(end)}, {end.Year}"
                : $"{CalendarMath.FormatGregorianShort(start)}, {start.Year} – {CalendarMath.FormatGregorianShort(end)}, {end.Year}";
            MonthSubText.Text = $"{month.NameEn} 1–{days}  ·  {range}";
        }

        var ctx = _calendar.GetYearContext(_displayedYear);
        YearNumberText.Text = Loc.YearLabel(_displayedYear);
        YearNumberText.FontFamily = am ? _ethiopicFont : _displayFont;
        YearNumberText.FontSize = am ? 14.5 : 13.5;
        YearEvangelistText.Text = am ? $"የ{ctx.EvangelistAm} ወንጌል" : $"{ctx.EvangelistEn} · {ctx.EvangelistAm}";
        YearEvangelistText.FontFamily = am ? _ethiopicFont : _uiFont;
        YearEvangelistText.FontSize = am ? 11.5 : 11;
        YearEvangelistText.Margin = am ? new Thickness(7, 0, 0, 0) : new Thickness(7, 1, 0, 0);

        _chipsUpdating = true;
        foreach (var chip in MonthChipsPanel.Children.OfType<RadioButton>())
        {
            if (chip.Tag is int m) chip.IsChecked = m == _displayedMonth;
        }
        _chipsUpdating = false;
    }

    private void UpdateHeaderToday()
    {
        var eth = EthiopianDate.FromGregorian(_today);
        HeaderTodayText.Text = Loc.IsAm
            ? $"ዛሬ · {Loc.WeekdayName(_today.DayOfWeek)}፣ {Loc.EthiopicCompact(eth)} {Loc.YearLabel(eth.Year)} · {Loc.GregorianShort(_today)}"
            : $"Today · {CalendarMath.WeekdayInfo(_today.DayOfWeek).ShortEn}, {CalendarMath.FormatGregorianShort(_today)}, {_today.Year}  ·  {CalendarMath.MonthInfo(eth.Month).ShortEn} {eth.Day}, {eth.Year} E.C.";
        HeaderTodayText.FontFamily = Loc.IsAm ? _ethiopicFont : _uiFont;
        HeaderTodayText.FontSize = Loc.IsAm ? 12 : 12.5;
    }

    private void BuildWeekdayHeader()
    {
        WeekdayHeaderGrid.Children.Clear();
        bool am = Loc.IsAm;
        foreach (var w in CalendarMath.WeekdayList)
        {
            bool sunday = w.Day == DayOfWeek.Sunday;
            bool fastDay = w.Day is DayOfWeek.Wednesday or DayOfWeek.Friday;
            Brush fg = sunday ? Pal.Crimson : fastDay ? Pal.GreenDark : Pal.TealDark;

            if (am)
            {
                WeekdayHeaderGrid.Children.Add(new TextBlock
                {
                    Text = w.NameAm,
                    FontFamily = _ethiopicFont,
                    FontSize = 13.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = fg,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                });
            }
            else
            {
                var sp = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                };
                sp.Children.Add(new TextBlock
                {
                    Text = w.NameEn, FontFamily = _uiFont, FontSize = 11, FontWeight = FontWeights.SemiBold,
                    Foreground = fg, VerticalAlignment = VerticalAlignment.Center,
                });
                sp.Children.Add(new TextBlock
                {
                    Text = w.NameAm, FontFamily = _ethiopicFont, FontSize = 12.5, Foreground = fg,
                    Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                });
                WeekdayHeaderGrid.Children.Add(sp);
            }
        }
    }

    private void BuildMonthChips()
    {
        bool am = Loc.IsAm;
        MonthChipsPanel.Children.Clear();
        var style = (Style)FindResource("MonthChipStyle");
        _chipsUpdating = true;
        for (int m = 1; m <= 13; m++)
        {
            var info = CalendarMath.MonthInfo(m);
            var chip = new RadioButton
            {
                Content = Loc.MonthChipLabel(m),
                Tag = m,
                Style = style,
                GroupName = "MonthChips",
                IsChecked = m == _displayedMonth,
                ToolTip = am ? info.NameAm : $"{info.NameEn} · {info.NameAm}",
                FontFamily = am ? _ethiopicFont : _uiFont,
                FontSize = am ? 12 : 11.5,
            };
            chip.Checked += MonthChip_Checked;
            MonthChipsPanel.Children.Add(chip);
        }
        _chipsUpdating = false;
    }

    private void MonthChip_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready || _chipsUpdating) return;
        if (sender is RadioButton { Tag: int month } && month != _displayedMonth)
            NavigateToMonth(_displayedYear, month);
    }

    private void BuildLegend()
    {
        LegendPanel.Children.Clear();
        bool am = Loc.IsAm;
        AddLegendItem(Loc.T("Major feast", "ዓብይ በዓል"), Pal.Crimson);
        AddLegendItem(Loc.T("Feast", "በዓል"), Pal.Gold);
        AddLegendItem(Loc.T("Fast", "ጾም"), Pal.Green);
        AddLegendItem(Loc.T("Voluntary fast", "በፈቃድ ጾም"), Pal.Amber);
        LegendHint.Text = Loc.T("Wed & Fri are weekly fasts", "ረቡዕና ዓርብ የሳምንት ጾም ናቸው");
        LegendHint.FontFamily = am ? _ethiopicFont : _uiFont;
        LegendHint.FontSize = am ? 10.5 : 10.5;
    }

    private void AddLegendItem(string text, Brush dot)
    {
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
        sp.Children.Add(new Border
        {
            Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = dot,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0),
        });
        sp.Children.Add(new TextBlock
        {
            Text = text,
            FontFamily = Loc.IsAm ? _ethiopicFont : _uiFont,
            FontSize = Loc.IsAm ? 11 : 10.5,
            Foreground = Pal.InkSoft,
            VerticalAlignment = VerticalAlignment.Center,
        });
        LegendPanel.Children.Add(sp);
    }

    private void BuildCalendarGrid()
    {
        _cells.Clear();
        CalendarGrid.Children.Clear();
        CalendarGrid.RowDefinitions.Clear();
        CalendarGrid.ColumnDefinitions.Clear();

        int days = CalendarMath.DaysInMonth(_displayedYear, _displayedMonth);
        var firstDate = CalendarMath.EthiopianToGregorian(_displayedYear, _displayedMonth, 1);
        int offset = (int)firstDate.DayOfWeek;
        int rows = Math.Max(1, (offset + days + 6) / 7);

        for (int c = 0; c < 7; c++)
            CalendarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        for (int r = 0; r < rows; r++)
            CalendarGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        for (int day = 1; day <= days; day++)
        {
            var date = CalendarMath.EthiopianToGregorian(_displayedYear, _displayedMonth, day);
            var cv = BuildCell(_calendar.GetDayInfo(date));
            int slot = offset + day - 1;
            int col = slot % 7;
            Grid.SetRow(cv.Root, slot / 7);
            Grid.SetColumn(cv.Root, col);
            CalendarGrid.Children.Add(cv.Root);
            _cells[date] = cv;
        }
    }

    private CellVisual BuildCell(DayInfo info)
    {
        bool today = info.Date == _today;
        bool am = Loc.IsAm;

        // Midnight tile: a rounded day tile floating inside the month panel.
        // State is shown with a tonal wash, a glowing border and a top light-bar.
        var root = new Border
        {
            CornerRadius = new CornerRadius(10),
            BorderThickness = new Thickness(1),
            BorderBrush = Pal.CellBorder,
            Background = Pal.CellDefault,
            Padding = new Thickness(0),
            Margin = new Thickness(2.5),
            Cursor = Cursors.Hand,
            ClipToBounds = true,
            ToolTip = BuildCellTooltip(info),
        };
        ToolTipService.SetInitialShowDelay(root, 550);
        ToolTipService.SetShowDuration(root, 20000);

        var stack = new StackPanel();

        // Top row: Ethiopian day number on the left, Gregorian date on the right.
        var top = new Grid();
        top.ColumnDefinitions.Add(new ColumnDefinition());
        top.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var dayNumber = new TextBlock
        {
            Text = am ? CalendarMath.EthiopicNumeral(info.Ethiopian.Day) : info.Ethiopian.Day.ToString(CultureInfo.InvariantCulture),
            FontFamily = am ? _ethiopicFont : _displayFont,
            FontSize = 21,
            FontWeight = FontWeights.Bold,
            LineHeight = 25,
            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            Foreground = today ? Pal.TealDark : (info.HasMajorFeast || info.IsSunday) ? Pal.Crimson : Pal.Ink,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, am ? -2 : -1, 0, 0),
        };
        top.Children.Add(dayNumber);

        var right = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
        right.Children.Add(new TextBlock
        {
            Text = am ? Loc.GregorianShort(info.Date) : CalendarMath.FormatGregorianShort(info.Date),
            FontFamily = am ? _ethiopicFont : _uiFont,
            FontSize = 9.5,
            Foreground = Pal.Muted,
            HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 1, 0, 0),
        });
        if (today)
        {
            right.Children.Add(new TextBlock
            {
                Text = Loc.T("TODAY", "ዛሬ"),
                FontFamily = am ? _ethiopicFont : _uiFont,
                FontSize = am ? 8.5 : 7.5,
                FontWeight = FontWeights.Bold,
                Foreground = Pal.TealDark,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 2, 0, 0),
            });
        }
        Grid.SetColumn(right, 1);
        top.Children.Add(right);
        stack.Children.Add(top);

        // Rubric tags: a small ink square and a label, no pill or box.
        var tags = new WrapPanel { Margin = new Thickness(0, 3, 0, 0) };
        if (info.Fast is { } fast)
        {
            string label = Loc.FastBadge(fast.IsWeekly, fast.Observance == FastObservance.Voluntary, false);
            Brush tagColor = fast.Observance == FastObservance.Voluntary ? Pal.Amber : Pal.GreenDark;
            tags.Children.Add(MakeTag(label, tagColor, am ? 8.5 : 8, new Thickness(0, 0, 6, 1)));
        }
        if (info.Feasts.Count > 0)
        {
            var topFeast = info.Feasts[0];
            tags.Children.Add(MakeTag(Loc.RankShort(topFeast.Rank), Pal.RankForeground(topFeast.Rank), am ? 8.5 : 8, new Thickness(0, 0, 6, 1)));
        }
        if (tags.Children.Count > 0) stack.Children.Add(tags);

        // Event and fasting-season lines
        var lines = BuildCellLines(info);
        if (lines.Count > 0)
        {
            var linePanel = new StackPanel { Margin = new Thickness(0, 1, 0, 0) };
            foreach (var (text, color) in lines)
            {
                linePanel.Children.Add(new TextBlock
                {
                    Text = text,
                    FontFamily = am ? _ethiopicFont : _uiFont,
                    FontSize = am ? 10 : 10.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = color,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    TextWrapping = TextWrapping.NoWrap,
                    LineHeight = am ? 15 : 14,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                });
            }
            stack.Children.Add(linePanel);
        }

        var marker = new Border
        {
            Height = 3,
            CornerRadius = new CornerRadius(1.5),
            Background = Brushes.Transparent,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            Margin = new Thickness(14, 0, 14, 0),
            IsHitTestVisible = false,
        };

        var content = new Border
        {
            Padding = new Thickness(9, 7, 8, 5),
            Child = stack,
        };

        var layer = new Grid();
        layer.Children.Add(content);
        layer.Children.Add(marker);
        root.Child = layer;

        var cv = new CellVisual { Root = root, Marker = marker, Date = info.Date, Info = info };
        root.MouseLeftButtonUp += (_, e) =>
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                SelectDate(info.Date);
                e.Handled = true;
            }
        };
        root.MouseEnter += (_, _) => { cv.Hover = true; ApplyCellStyle(cv); };
        root.MouseLeave += (_, _) => { cv.Hover = false; ApplyCellStyle(cv); };

        ApplyCellStyle(cv);
        return cv;
    }

    private static List<(string Text, Brush Color)> BuildCellLines(DayInfo info)
    {
        var lines = new List<(string, Brush)>(2);
        bool am = Loc.IsAm;

        if (info.Feasts.Count > 0)
        {
            var f = info.Feasts[0];
            lines.Add((am ? Loc.FeastShort(f) : f.ShortEn, Pal.RankForeground(f.Rank)));
        }

        if (info.Fast is { } fast)
        {
            if (fast.Observance == FastObservance.Required && !fast.IsWeekly)
            {
                if (am)
                    lines.Add((Loc.FastSeasonShort(fast.Id, false, false, fast.NameAm, fast.NameEn), Pal.GreenDark));
                else if (FastShortNames.TryGetValue(fast.Id, out var name))
                    lines.Add((name, Pal.GreenDark));
            }
            else if (fast.Observance == FastObservance.Voluntary && fast.Id == "tsige")
            {
                lines.Add((am ? Loc.FastSeasonShort(fast.Id, false, true, fast.NameAm, fast.NameEn) : "Tsome Tsige", Pal.Amber));
            }
        }

        if (info.Feasts.Count > 1 && lines.Count < 2)
        {
            var f = info.Feasts[1];
            lines.Add((am ? Loc.FeastShort(f) : f.ShortEn, Pal.RankForeground(f.Rank)));
        }

        if (lines.Count > 2) lines.RemoveRange(2, lines.Count - 2);
        return lines;
    }

    private void ApplyCellStyle(CellVisual cv)
    {
        bool selected = cv.Date == _selectedDate;
        bool today = cv.Date == _today;
        var info = cv.Info;

        Brush bg;
        if (selected) bg = Pal.SelectedBg;
        else if (today) bg = Pal.TealPale;
        else if (cv.Hover) bg = Pal.HoverBg;
        else if (info.HasMajorFeast) bg = Pal.CellMajor;
        else if (info.Fast is { Observance: FastObservance.Required, IsWeekly: false }) bg = Pal.CellFast;
        else if (info.Fast is { Observance: FastObservance.Voluntary }) bg = Pal.CellVol;
        else if (info.Fast is { IsWeekly: true }) bg = Pal.CellWeekly;
        else if (info.Feasts.Count > 0) bg = Pal.CellFeast;
        else bg = Pal.CellDefault;

        cv.Root.Background = bg;
        cv.Root.BorderBrush = selected ? Pal.Gold : today ? Pal.Teal : cv.Hover ? Pal.TealBright : Pal.CellBorder;
        cv.Marker.Background = selected ? Pal.Gold : today ? Pal.Teal : cv.Hover ? Pal.TealBright : Brushes.Transparent;
    }

    private string BuildCellTooltip(DayInfo info)
    {
        var sb = new StringBuilder();
        bool am = Loc.IsAm;
        if (am)
        {
            sb.AppendLine($"{Loc.WeekdayName(info.Date.DayOfWeek)}፣ {Loc.EthiopicCompact(info.Ethiopian)} {Loc.YearLabel(info.Ethiopian.Year)} · {Loc.GregorianLong(info.Date)}");
            foreach (var f in info.Feasts)
                sb.AppendLine($"• {f.NameAm} ({Loc.RankLabel(f.Rank)})");
            if (info.Fast is { } fast)
            {
                string extra = fast.IsWeekly ? "የሳምንት" : fast.HasProgress ? $"ቀን {Loc.Num(fast.DayNumber)} ከ{Loc.Num(fast.TotalDays)}" : "";
                sb.AppendLine($"ጾም፦ {Loc.FastName(fast)}" + (extra.Length > 0 ? $" ({extra})" : ""));
                if (fast.EveNoteAm is not null) sb.AppendLine(fast.EveNoteAm);
            }
            if (info.IsPaschalSeason)
                sb.AppendLine($"የትንሣኤ ወቅት — ቀን {Loc.Num(info.PaschalDay)} ከ፶");
            foreach (var m in info.Monthly)
                sb.AppendLine($"ወርሃዊ በዓል፦ {m.NameAm}");
            int synCount = _synaxarium.Get(info.Ethiopian.Month, info.Ethiopian.Day).Count;
            if (synCount > 0) sb.AppendLine($"የስንክሳር ማስታወሻዎች፦ {Loc.Num(synCount)}");
        }
        else
        {
            sb.AppendLine($"{CalendarMath.MonthInfo(info.Ethiopian.Month).NameEn} {info.Ethiopian.Day}, {info.Ethiopian.Year} E.C.  ·  {CalendarMath.FormatGregorianLong(info.Date)}");
            foreach (var f in info.Feasts)
                sb.AppendLine($"• {f.NameEn}");
            if (info.Fast is { } fast)
            {
                string extra = fast.IsWeekly ? "weekly" : fast.HasProgress ? $"day {fast.DayNumber} of {fast.TotalDays}" : "";
                sb.AppendLine($"Fast: {fast.NameEn}" + (extra.Length > 0 ? $" ({extra})" : ""));
                if (fast.EveNoteEn is not null) sb.AppendLine(fast.EveNoteEn);
            }
            if (info.IsPaschalSeason)
                sb.AppendLine($"Paschal season — day {info.PaschalDay} of 50");
            foreach (var m in info.Monthly)
                sb.AppendLine($"Monthly commemoration: {m.NameEn}");
            int synCount = _synaxarium.Get(info.Ethiopian.Month, info.Ethiopian.Day).Count;
            if (synCount > 0) sb.AppendLine($"{synCount} Synaxarium commemorations");
        }
        return sb.ToString().TrimEnd();
    }

    // =====================================================================
    // Sidebar and tabs
    // =====================================================================

    private void UpdateSidebar(bool scrollTop = false)
    {
        UpdateDayView();

        if (_tabIndex == 1) RefreshUpcoming();
        else if (_tabIndex == 2) RefreshSearch();

        if (scrollTop) DayScroll.ScrollToTop();
    }

    private void SidebarTab_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        if (ReferenceEquals(sender, DayTab)) ShowTab(0);
        else if (ReferenceEquals(sender, UpcomingTab)) ShowTab(1);
        else if (ReferenceEquals(sender, SearchTab)) ShowTab(2);
    }

    private void ShowTab(int index)
    {
        _tabIndex = index;
        DayScroll.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
        UpcomingScroll.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
        SearchPanel.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;

        if (index == 1)
        {
            RefreshUpcoming();
        }
        else if (index == 2)
        {
            RefreshSearch();
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (SearchPanel.IsVisible)
                {
                    SearchBox.Focus();
                    SearchBox.CaretIndex = SearchBox.Text.Length;
                }
            }), DispatcherPriority.Input);
        }
    }

    // =====================================================================
    // Day view
    // =====================================================================

    private void UpdateDayView()
    {
        var info = _calendar.GetDayInfo(_selectedDate);
        bool isToday = _selectedDate == _today;
        var month = CalendarMath.MonthInfo(info.Ethiopian.Month);
        var wd = CalendarMath.WeekdayInfo(info.Date.DayOfWeek);
        var ctx = _calendar.GetYearContext(info.Ethiopian.Year);
        bool am = Loc.IsAm;

        HeroWeekday.Text = am ? wd.NameAm : $"{wd.NameEn}  ·  {wd.NameTranslit}";
        HeroWeekday.FontFamily = am ? _ethiopicFont : _uiFont;
        HeroWeekday.FontSize = am ? 15 : 13.5;

        HeroDateMain.Text = am
            ? $"{month.NameAm} {CalendarMath.EthiopicNumeral(info.Ethiopian.Day)}"
            : $"{month.NameEn} {info.Ethiopian.Day}";
        HeroDateMain.FontFamily = am ? _ethiopicFont : _displayFont;
        HeroDateMain.FontSize = am ? 29 : 30;

        HeroYear.Text = Loc.YearLabel(info.Ethiopian.Year);
        HeroYear.FontFamily = am ? _ethiopicFont : _uiFont;
        HeroYear.FontSize = am ? 11 : 12;
        HeroYear.Margin = am ? new Thickness(8, 0, 0, 10) : new Thickness(8, 0, 0, 7);

        HeroGregorian.Text = am
            ? $"{Loc.GregorianLong(info.Date)} · {Loc.AmeteAlem(ctx.AmeteAlem)}"
            : $"{CalendarMath.FormatGregorianLong(info.Date)}  ·  Amete Alem {ctx.AmeteAlem}";
        HeroGregorian.FontFamily = am ? _ethiopicFont : _uiFont;
        HeroGregorian.FontSize = am ? 10.5 : 11.5;
        HeroGregorian.LineHeight = am ? 17 : 16;

        HeroBadges.Children.Clear();
        if (isToday)
            HeroBadges.Children.Add(MakeHeroBadge(Loc.T("TODAY", "ዛሬ"), Pal.Crimson));
        if (info.IsPaschalSeason)
            HeroBadges.Children.Add(MakeHeroBadge(
                am ? $"የትንሣኤ ወቅት · ቀን {Loc.Num(info.PaschalDay)} ከ፶" : $"PASCHA · DAY {info.PaschalDay} OF 50",
                Pal.GoldDeep));
        if (info.Fast is { } fast)
        {
            if (fast.Observance == FastObservance.Voluntary)
            {
                string label = am
                    ? (fast.HasProgress ? $"በፈቃድ ጾም · ቀን {Loc.Num(fast.DayNumber)} ከ{Loc.Num(fast.TotalDays)}" : "በፈቃድ ጾም")
                    : (fast.HasProgress ? $"VOLUNTARY FAST · DAY {fast.DayNumber} OF {fast.TotalDays}" : "VOLUNTARY FAST");
                HeroBadges.Children.Add(MakeHeroBadge(label, Pal.Amber));
            }
            else if (fast.IsWeekly)
            {
                HeroBadges.Children.Add(MakeHeroBadge(Loc.T("WEEKLY FAST", "የሳምንት ጾም"), Pal.GreenDark));
            }
            else
            {
                string label = am
                    ? (fast.HasProgress ? $"ጾም · ቀን {Loc.Num(fast.DayNumber)} ከ{Loc.Num(fast.TotalDays)}" : "ጾም")
                    : (fast.HasProgress ? $"FASTING · DAY {fast.DayNumber} OF {fast.TotalDays}" : "FASTING");
                HeroBadges.Children.Add(MakeHeroBadge(label, Pal.GreenDark));
            }
        }
        if (info.Feasts.Count > 0)
        {
            var top = info.Feasts[0];
            HeroBadges.Children.Add(MakeHeroBadge(Loc.HeroRankLabel(top.Rank), Pal.RankForeground(top.Rank)));
        }

        BuildDayContent(info);
    }

    private void BuildDayContent(DayInfo info)
    {
        DayContentPanel.Children.Clear();
        bool am = Loc.IsAm;

        if (info.IsPaschalSeason)
        {
            var banner = MakeCallout(Pal.GoldLight, Pal.Gold, padding: new Thickness(14, 11, 14, 12));
            banner.Margin = new Thickness(0, 0, 0, 12);
            var sp = new StackPanel();
            if (am)
            {
                sp.Children.Add(MakeText($"የትንሣኤ ወቅት · ቀን {Loc.Num(info.PaschalDay)} ከ፶", 13.5, Pal.GoldDark, FontWeights.Bold, _ethiopicFont));
                AddCardBody(sp, "ከትንሣኤ እስከ ጰራቅሊጦስ ያሉት አምሳ ቀናት የደስታ ወቅት ናቸው፤ ጾም አይጾምም፤ ምዕመናንም አይሰግዱም።", top: 4);
            }
            else
            {
                var head = new StackPanel { Orientation = Orientation.Horizontal };
                head.Children.Add(MakeText($"Paschal season · Day {info.PaschalDay} of 50", 13.5, Pal.GoldDark, FontWeights.Bold));
                head.Children.Add(new TextBlock
                {
                    Text = "የትንሣኤ ወቅት", FontFamily = _ethiopicFont, FontSize = 13, Foreground = Pal.GoldDark,
                    Margin = new Thickness(8, 1, 0, 0), VerticalAlignment = VerticalAlignment.Center,
                });
                sp.Children.Add(head);
                AddCardBody(sp, "The fifty days from Fasika to Pentecost are a season of joy: no fasting is observed and the faithful do not kneel.", top: 4);
            }
            banner.Child = sp;
            DayContentPanel.Children.Add(banner);
        }

        if (info.Fast is { } fast)
        {
            DayContentPanel.Children.Add(BuildFastCard(fast, info.Date));
        }
        else if (!info.IsPaschalSeason)
        {
            var card = MakeCallout(Pal.SandBg, Pal.Muted, padding: new Thickness(14, 10, 13, 11));
            card.Margin = new Thickness(0, 0, 0, 12);
            var sp = new StackPanel();
            if (am)
            {
                sp.Children.Add(MakeText("ዛሬ የጾም ቀን አይደለም", 13.5, Pal.Ink, FontWeights.SemiBold, _ethiopicFont));
                AddCardBody(sp, "የተጠበቀ ጾም አልተሾመም — ጾሙ ተነስቷል።", top: 1);
            }
            else
            {
                sp.Children.Add(MakeText("Not a fasting day", 12.5, Pal.Ink, FontWeights.SemiBold));
                AddCardBody(sp, "No required fast is appointed — fasting is lifted today.", top: 1);
            }
            card.Child = sp;
            DayContentPanel.Children.Add(card);
        }

        foreach (var feast in info.Feasts)
            DayContentPanel.Children.Add(BuildFeastCard(feast));

        if (info.Monthly.Count > 0)
        {
            AddSectionTitle(DayContentPanel, Loc.T("Monthly commemoration", "ወርሃዊ በዓል"));
            foreach (var m in info.Monthly)
            {
                var card = MakeCallout(Pal.TealPale, Pal.Teal, padding: new Thickness(14, 10, 14, 11));
                card.Margin = new Thickness(0, 0, 0, 10);
                var sp = new StackPanel();
                AddCardTitle(sp, am ? m.NameAm : m.NameEn, am ? null : m.NameAm, Pal.Ink, Pal.TealDark, am ? 15.5 : 13.5);
                string sub = am
                    ? $"በየወሩ ከመስከረም እስከ ነሐሴ በ{Loc.Num(info.Ethiopian.Day)}ኛው ቀን ይታሰባል።"
                    : $"Commemorated on day {info.Ethiopian.Day} of every month, Meskerem through Nehase.";
                AddCardBody(sp, sub, top: 4);
                card.Child = sp;
                DayContentPanel.Children.Add(card);
            }
        }

        // Synaxarium
        var synEntries = _synaxarium.Get(info.Ethiopian.Month, info.Ethiopian.Day);
        AddSectionTitle(DayContentPanel, Loc.T("Synaxarium", "ስንክሳር"), null,
            synEntries.Count > 0 ? Loc.CommemorationCount(synEntries.Count) : null, top: 18);

        if (synEntries.Count > 0)
        {
            // Ruled ledger list — no boxed card, no circular number chips.
            var list = new StackPanel();
            list.Children.Add(new Border { Height = 1, Background = Pal.InkRule });
            foreach (var entry in synEntries)
            {
                var row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(27) });
                row.ColumnDefinitions.Add(new ColumnDefinition());

                var ordinal = new TextBlock
                {
                    Text = CalendarMath.EthiopicNumeral(entry.Ordinal),
                    FontFamily = _ethiopicFont, FontSize = 12.5, Foreground = Pal.GoldDeep,
                    VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Left,
                    Margin = new Thickness(0, am ? 1 : 4, 0, 0),
                };
                row.Children.Add(ordinal);

                var textSp = new StackPanel();
                Grid.SetColumn(textSp, 1);
                if (am)
                {
                    string title = entry.TitleAm.Length > 0 ? entry.TitleAm : entry.TitleEn;
                    textSp.Children.Add(MakeText(title, 12.5, Pal.Ink, FontWeights.SemiBold, _ethiopicFont, wrap: true, lineHeight: 20));
                }
                else
                {
                    textSp.Children.Add(MakeText(entry.TitleEn, 12.5, Pal.Ink, FontWeights.SemiBold, wrap: true, lineHeight: 17.5));
                    if (entry.TitleAm.Length > 0)
                    {
                        textSp.Children.Add(new TextBlock
                        {
                            Text = entry.TitleAm, FontFamily = _ethiopicFont, FontSize = 12.5, Foreground = Pal.EthiopicInk,
                            TextWrapping = TextWrapping.Wrap, LineHeight = 20, LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                            Margin = new Thickness(0, 2, 0, 0),
                        });
                    }
                }
                row.Children.Add(textSp);

                var rowBorder = new Border
                {
                    BorderBrush = Pal.RuleSoft,
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Padding = new Thickness(0, 8, 6, 8),
                    Child = row,
                };
                if (entry.TitleGe.Length > 0) rowBorder.ToolTip = entry.TitleGe;
                list.Children.Add(rowBorder);
            }
            DayContentPanel.Children.Add(list);

            var link = new Button
            {
                Content = am
                    ? $"የ{Loc.MonthName(info.Ethiopian.Month)} {CalendarMath.EthiopicNumeral(info.Ethiopian.Day)} ሙሉ ስንክሳር በAtrons.et ያንብቡ  ↗"
                    : $"Read the full Synaxarium for {CalendarMath.MonthInfo(info.Ethiopian.Month).NameEn} {info.Ethiopian.Day} on Atrons.et  ↗",
                Style = (Style)FindResource("LinkButtonStyle"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(-2, 8, 0, 0),
                FontFamily = am ? _ethiopicFont : _uiFont,
                FontSize = am ? 11.5 : 11.5,
            };
            link.Click += (_, _) => OpenUrl(SynaxariumStore.GetUrl(info.Ethiopian.Month, info.Ethiopian.Day));
            DayContentPanel.Children.Add(link);

            var note = MakeText(
                am
                    ? "ርዕሶቹ ከAtrons.et የተወሰዱ ናቸው፤ ሙሉ ንባቡ በነሱ ድረ-ገጽ ይከፈታል።"
                    : "Titles are from Atrons.et, shown in English, Amharic and Ge'ez; the full readings open on their site.",
                10.5, Pal.Faint, family: am ? _ethiopicFont : _uiFont, wrap: true, lineHeight: am ? 16 : 15);
            note.Margin = new Thickness(0, 2, 0, 0);
            DayContentPanel.Children.Add(note);
        }
        else
        {
            var empty = MakeCallout(Pal.SandBg, Pal.Muted, padding: new Thickness(14, 11, 13, 12));
            var sp = new StackPanel();
            if (am)
            {
                sp.Children.Add(MakeText("ለዚህ ቀን የስንክሳር ገጽ የለም", 13, Pal.Ink, FontWeights.SemiBold, _ethiopicFont));
                AddCardBody(sp, "Atrons.et በተዘጋጀው የመጠንቀቂያ ዓመት ብቻ በሚከሰተው ጳጉሜ ፮ ቀን የማስታወሻ ገጽ አያቀርብም። የጳጉሜ ፭ን ማስታወሻዎች ግን ማንበብ ይችላሉ።", top: 3);
            }
            else
            {
                sp.Children.Add(MakeText("No Synaxarium page for this day", 12.5, Pal.Ink, FontWeights.SemiBold));
                AddCardBody(sp, "Atrons.et does not publish a commemoration page for Pagume 6, which occurs only in leap years. You can still read the entries for Pagume 5.", top: 3);
            }
            var link = new Button
            {
                Content = Loc.T("Open Pagume 5 on Atrons.et  ↗", "ጳጉሜ ፭ን በAtrons.et ይክፈቱ  ↗"),
                Style = (Style)FindResource("LinkButtonStyle"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(-2, 7, 0, 0),
                FontFamily = am ? _ethiopicFont : _uiFont,
            };
            link.Click += (_, _) => OpenUrl(SynaxariumStore.GetUrl(13, 5));
            sp.Children.Add(link);
            empty.Child = sp;
            DayContentPanel.Children.Add(empty);
        }
    }

    private FrameworkElement BuildFastCard(FastStatus fast, DateOnly date)
    {
        bool am = Loc.IsAm;
        bool voluntary = fast.Observance == FastObservance.Voluntary;
        bool weekly = fast.IsWeekly;
        Brush bg = voluntary ? Pal.AmberLight : weekly ? Pal.FastWeeklyBg : Pal.GreenLight;
        Brush accent = voluntary ? Pal.Amber : Pal.Green;
        Brush accentDark = voluntary ? Pal.DarkGold : Pal.GreenDark;

        var card = MakeCallout(bg, accent, padding: new Thickness(14, 11, 14, 13));
        card.Margin = new Thickness(0, 0, 0, 12);

        var sp = new StackPanel();

        var header = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        header.ColumnDefinitions.Add(new ColumnDefinition());
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var tag = MakeTag(Loc.FastCardBadge(weekly, voluntary), accentDark, am ? 9.5 : 9);
        tag.HorizontalAlignment = HorizontalAlignment.Left;
        tag.VerticalAlignment = VerticalAlignment.Center;
        header.Children.Add(tag);

        string? right = fast.HasProgress
            ? (am ? $"ቀን {Loc.Num(fast.DayNumber)} ከ{Loc.Num(fast.TotalDays)}" : $"Day {fast.DayNumber} of {fast.TotalDays}")
            : weekly ? Loc.T("Every Wed & Fri", "በየረቡዕና በየዓርብ") : null;
        if (right is not null)
        {
            var rt = MakeText(right, 11.5, accentDark, FontWeights.Bold, am ? _ethiopicFont : _uiFont);
            rt.HorizontalAlignment = HorizontalAlignment.Right;
            rt.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(rt, 1);
            header.Children.Add(rt);
        }
        sp.Children.Add(header);

        AddCardTitle(sp, Loc.FastName(fast), am ? null : fast.NameAm, Pal.Ink, accentDark, am ? 17.5 : 15.5);
        AddCardBody(sp, Loc.FastDescription(fast), top: 6);

        if (fast.HasProgress)
        {
            var track = new Border
            {
                Height = 7, Background = Pal.Track, BorderBrush = Pal.WithAlpha(accent, 0x55), BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(3.5), Margin = new Thickness(0, 13, 0, 7), ClipToBounds = true,
            };
            var fill = new Grid { Margin = new Thickness(1) };
            fill.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(fast.Progress, 0.02), GridUnitType.Star) });
            fill.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(1 - fast.Progress, 0.02), GridUnitType.Star) });
            fill.Children.Add(new Border { Background = accent, CornerRadius = new CornerRadius(2.5) });
            track.Child = fill;
            sp.Children.Add(track);

            var start = date.AddDays(-(fast.DayNumber - 1));
            var end = date.AddDays(fast.TotalDays - fast.DayNumber);
            int remaining = fast.TotalDays - fast.DayNumber;
            var footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition());
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var rangeText = MakeText(Loc.GregorianRange(start, end), 10.5, Pal.Muted, FontWeights.SemiBold, am ? _ethiopicFont : _uiFont);
            footer.Children.Add(rangeText);
            var rem = MakeText(Loc.DaysLeft(remaining), 10.5, accentDark, FontWeights.Bold, am ? _ethiopicFont : _uiFont);
            rem.HorizontalAlignment = HorizontalAlignment.Right;
            Grid.SetColumn(rem, 1);
            footer.Children.Add(rem);
            sp.Children.Add(footer);
        }

        string? eveNote = am ? (fast.EveNoteAm ?? fast.EveNoteEn) : fast.EveNoteEn;
        if (fast.IsStrictEve && eveNote is not null)
        {
            var note = MakeCallout(Pal.GahadBg, Pal.Crimson, padding: new Thickness(11, 8, 11, 9));
            note.Margin = new Thickness(0, 10, 0, 0);
            var nsp = new StackPanel();
            nsp.Children.Add(MakeText(eveNote, 12, Pal.RedDark, FontWeights.SemiBold, am ? _ethiopicFont : _uiFont, wrap: true, lineHeight: am ? 19 : 17));
            if (!am && fast.EveNoteAm is not null)
            {
                nsp.Children.Add(new TextBlock
                {
                    Text = fast.EveNoteAm, FontFamily = _ethiopicFont, FontSize = 12.5, Foreground = Pal.RedDark,
                    TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0),
                });
            }
            note.Child = nsp;
            sp.Children.Add(note);
        }

        card.Child = sp;
        return card;
    }

    private FrameworkElement BuildFeastCard(FeastOccurrence feast)
    {
        bool am = Loc.IsAm;
        Brush fg = Pal.RankForeground(feast.Rank);
        var card = MakeCallout(Pal.RankBackground(feast.Rank), fg, padding: new Thickness(14, 11, 14, 12));
        card.Margin = new Thickness(0, 0, 0, 12);

        var sp = new StackPanel();

        var header = new Grid { Margin = new Thickness(0, 0, 0, 6) };
        header.ColumnDefinitions.Add(new ColumnDefinition());
        header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var tag = MakeTag(Loc.RankLabelUpper(feast.Rank), fg, am ? 9.5 : 9);
        tag.HorizontalAlignment = HorizontalAlignment.Left;
        tag.VerticalAlignment = VerticalAlignment.Center;
        header.Children.Add(tag);
        var kind = MakeText(Loc.FeastKindLabel(feast.IsMovable), 10, Pal.Muted, FontWeights.SemiBold, am ? _ethiopicFont : _uiFont);
        kind.VerticalAlignment = VerticalAlignment.Center;
        kind.HorizontalAlignment = HorizontalAlignment.Right;
        Grid.SetColumn(kind, 1);
        header.Children.Add(kind);
        sp.Children.Add(header);

        AddCardTitle(sp, Loc.FeastName(feast), am ? null : feast.NameAm, Pal.Ink, fg, am ? 17.5 : 15.5);
        AddCardBody(sp, Loc.FeastDescription(feast), top: 6);

        card.Child = sp;
        return card;
    }

    // =====================================================================
    // Upcoming tab
    // =====================================================================

    private void RefreshUpcoming(bool force = false)
    {
        if (!force && _upcomingBuilt && _upcomingFor == _today) return;

        _upcoming = _calendar.GetUpcomingEvents(_today, 30).ToList();
        _upcomingFor = _today;
        _upcomingBuilt = true;

        UpcomingPanel.Children.Clear();
        AddSectionTitle(UpcomingPanel, Loc.T("Upcoming feasts & fasts", "መጪ በዓላትና ጾማት"), null, null, top: 0);
        string sub = Loc.IsAm
            ? $"ከዛሬ ጀምሮ፣ {Loc.GregorianLong(_today)} · ቀጣይ {Loc.Num(_upcoming.Count)} ክስተቶች። ዕለቱን ለመክፈት ይመርጡ።"
            : $"From today, {CalendarMath.FormatGregorianLong(_today)} · next {_upcoming.Count} events. Select one to open its day.";
        var subText = MakeText(sub, 11.5, Pal.Muted, family: Loc.IsAm ? _ethiopicFont : _uiFont, wrap: true, lineHeight: Loc.IsAm ? 18 : 16.5);
        subText.Margin = new Thickness(0, -4, 0, 10);
        UpcomingPanel.Children.Add(subText);

        foreach (var ev in _upcoming)
            UpcomingPanel.Children.Add(BuildUpcomingRow(ev));

        UpcomingScroll.ScrollToTop();
    }

    private FrameworkElement BuildUpcomingRow(UpcomingEvent ev)
    {
        bool am = Loc.IsAm;
        FeastRank rank = ev.Rank ?? FeastRank.Saint;
        Brush fg = ev.IsFast ? Pal.GreenDark : Pal.RankForeground(rank);

        var button = new Button { Style = (Style)FindResource("ListRowButtonStyle") };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.Children.Add(MakeDateBadge(ev.Date, ev.Ethiopian, fg));

        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        string tag = ev.IsFast ? Loc.T("FAST BEGINS", "ጾም ይጀምራል") : Loc.HeroRankLabel(rank);
        sp.Children.Add(MakeTag(tag, fg, am ? 9 : 8.5));
        string title = am ? ev.TitleAm : ev.TitleEn;
        var titleText = MakeText(title, 12.5, Pal.Ink, FontWeights.SemiBold, am ? _ethiopicFont : _uiFont, wrap: true, lineHeight: am ? 19 : 17);
        titleText.Margin = new Thickness(0, 1, 0, 0);
        sp.Children.Add(titleText);
        if (!am && !string.IsNullOrEmpty(ev.TitleAm) && !ev.IsFast)
        {
            sp.Children.Add(new TextBlock
            {
                Text = ev.TitleAm, FontFamily = _ethiopicFont, FontSize = 12.5, Foreground = Pal.EthiopicInk,
                TextWrapping = TextWrapping.Wrap, LineHeight = 19, LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                Margin = new Thickness(0, 1, 0, 0),
            });
        }
        Grid.SetColumn(sp, 1);
        grid.Children.Add(sp);

        var rel = MakeText(Loc.RelativeDay(ev.Date, _today), 10.5, Pal.Muted, FontWeights.SemiBold, am ? _ethiopicFont : _uiFont);
        rel.VerticalAlignment = VerticalAlignment.Top;
        rel.HorizontalAlignment = HorizontalAlignment.Right;
        rel.Margin = new Thickness(8, 4, 0, 0);
        Grid.SetColumn(rel, 2);
        grid.Children.Add(rel);

        button.Content = grid;
        button.Click += (_, _) =>
        {
            SelectDate(ev.Date);
            DayTab.IsChecked = true;
        };
        return button;
    }

    // =====================================================================
    // Search tab
    // =====================================================================

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        SearchHint.Visibility = string.IsNullOrEmpty(SearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
        if (!_ready || _tabIndex != 2) return;
        RefreshSearch();
    }

    private static string MakeHaystack(params string[] parts)
    {
        string joined = string.Join(" ", parts).ToLowerInvariant();
        return SaintPattern.Replace(joined, "saint ");
    }

    private static string NormalizeToken(string token)
    {
        string t = token.Trim(' ', '.', ',', ';', ':', '!', '?', '(', ')', '"', '\'', '“', '”', '፣', '።').ToLowerInvariant();
        return t is "st" ? "saint" : t;
    }

    private void EnsureSearchIndex()
    {
        if (_searchIndexYear == _displayedYear) return;

        var items = new List<SearchItem>();
        foreach (var date in _calendar.EnumerateEthiopianYear(_displayedYear))
        {
            var info = _calendar.GetDayInfo(date);
            foreach (var f in info.Feasts)
            {
                items.Add(new SearchItem(date, info.Ethiopian, f.NameEn, f.NameAm, true, f.Rank,
                    MakeHaystack(f.NameEn, f.NameAm, f.Description, f.DescriptionAm)));
            }
            foreach (var entry in _synaxarium.Get(info.Ethiopian.Month, info.Ethiopian.Day))
            {
                items.Add(new SearchItem(date, info.Ethiopian, entry.TitleEn, entry.TitleAm, false, null,
                    MakeHaystack(entry.TitleEn, entry.TitleAm, entry.TitleGe)));
            }
        }
        _searchIndex = items;
        _searchIndexYear = _displayedYear;
    }

    private void RefreshSearch()
    {
        EnsureSearchIndex();
        SearchResultsPanel.Children.Clear();
        bool am = Loc.IsAm;
        var locFont = am ? _ethiopicFont : _uiFont;

        string query = SearchBox.Text.Trim();
        if (query.Length == 0)
        {
            var head = MakeText(
                am ? $"የ{Loc.YearLabel(_displayedYear)} ስንክሳርና በዓላት ፍለጋ" : $"Search the Synaxarium & feasts of {_displayedYear} E.C.",
                12.5, Pal.Ink, FontWeights.SemiBold, locFont, wrap: true, lineHeight: am ? 20 : 18);
            SearchResultsPanel.Children.Add(head);
            var sub = MakeText(
                am ? "በአማርኛ ወይም በእንግሊዝኛ ስም ይጻፉ። ውጤቶቹ በቀን መቁጠሪያው የሚታዩትን የዓመቱን ቀናት ሁሉ ይሸፍናሉ።"
                    : "Type a name in English or Amharic. Results cover every day of the year shown on the calendar.",
                11.5, Pal.Muted, family: locFont, wrap: true, lineHeight: am ? 18 : 17);
            sub.Margin = new Thickness(0, 4, 0, 12);
            SearchResultsPanel.Children.Add(sub);

            var chipsLabel = MakeText(Loc.T("TRY A SEARCH", "ይሞክሩ"), 9.5, Pal.Faint, FontWeights.Bold, locFont);
            chipsLabel.Margin = new Thickness(0, 0, 0, 7);
            SearchResultsPanel.Children.Add(chipsLabel);

            string[] terms = am
                ? new[] { "መስቀል", "ገና", "ትንሣኤ", "ማርያም", "ሚካኤል", "ገብርኤል", "ኪዳነ ምሕረት", "ጴጥሮስ", "ተክለ ሃይማኖት", "አረጋዊ" }
                : new[] { "Meskel", "Genna", "Fasika", "Mariam", "Michael", "Gabriel", "Kidane Mihret", "Peter", "Tekle Haymanot", "Aregawi" };
            var wrap = new WrapPanel();
            foreach (var term in terms)
            {
                var chip = new Button
                {
                    Content = term,
                    Style = (Style)FindResource("SmallChipButtonStyle"),
                    FontFamily = locFont,
                    FontSize = am ? 12 : 11.5,
                };
                chip.Click += (_, _) =>
                {
                    SearchBox.Text = term;
                    SearchBox.CaretIndex = term.Length;
                    SearchBox.Focus();
                };
                wrap.Children.Add(chip);
            }
            SearchResultsPanel.Children.Add(wrap);
            return;
        }

        var tokens = query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(NormalizeToken)
            .Where(t => t.Length > 0)
            .ToArray();
        var matches = _searchIndex
            .Where(i => tokens.All(t => i.Haystack.Contains(t, StringComparison.Ordinal)))
            .ToList();

        string summaryText = am
            ? (matches.Count == 0
                ? $"በ{Loc.YearLabel(_displayedYear)} ውስጥ ለ«{query}» ውጤት አልተገኘም"
                : $"በ{Loc.YearLabel(_displayedYear)} ውስጥ ለ«{query}» {Loc.ResultCount(matches.Count)}")
            : (matches.Count == 0
                ? $"No matches for “{query}” in {_displayedYear} E.C."
                : $"{matches.Count} result{(matches.Count == 1 ? "" : "s")} for “{query}” in {_displayedYear} E.C.");
        var summary = MakeText(summaryText, 11.5, Pal.Muted, FontWeights.SemiBold, locFont, wrap: true, lineHeight: am ? 18 : 17);
        summary.Margin = new Thickness(0, 2, 0, 9);
        SearchResultsPanel.Children.Add(summary);

        if (matches.Count == 0)
        {
            var empty = MakeText(
                am ? "አጠር ያለ ስም ይሞክሩ ወይም በአማርኛና በእንግሊዝኛ አጻጻፉን ያረጋግጡ። ፍለጋው በአሁኑ ዓመት በዓላትንና ስንክሳርን ይሸፍናል።"
                    : "Try a shorter name, or check the spelling in English or Amharic. Search covers the feasts and Synaxarium of the year currently shown on the calendar.",
                12, Pal.Muted, family: locFont, wrap: true, lineHeight: am ? 19 : 18);
            empty.Margin = new Thickness(0, 2, 0, 0);
            SearchResultsPanel.Children.Add(empty);
            return;
        }

        const int max = 70;
        foreach (var item in matches.Take(max))
            SearchResultsPanel.Children.Add(BuildSearchRow(item));

        if (matches.Count > max)
        {
            var more = MakeText(
                am ? $"የመጀመሪያዎቹ {Loc.Num(max)} ውጤቶች ታይተዋል። ጥቂት ውጤቶችን ለማየት ፍለጋውን ያጥሩ።"
                    : $"Showing the first {max} matches. Refine your search to see fewer results.",
                11, Pal.Faint, family: locFont, wrap: true, lineHeight: am ? 17 : 16);
            more.Margin = new Thickness(0, 6, 0, 0);
            SearchResultsPanel.Children.Add(more);
        }
        SearchScroll.ScrollToTop();
    }

    private FrameworkElement BuildSearchRow(SearchItem item)
    {
        bool am = Loc.IsAm;
        var locFont = am ? _ethiopicFont : _uiFont;
        Brush fg = item.IsFeast && item.Rank is { } rank ? Pal.RankForeground(rank) : Pal.TealDark;

        var button = new Button { Style = (Style)FindResource("ListRowButtonStyle") };
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.Children.Add(MakeDateBadge(item.Date, item.Ethiopian, fg));

        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        string tag = item.IsFeast && item.Rank is { } r ? Loc.HeroRankLabel(r) : Loc.T("SYNAXARIUM", "ስንክሳር");
        sp.Children.Add(MakeTag(tag, fg, am ? 9 : 8.5));

        if (am)
        {
            string title = item.TitleAm.Length > 0 ? item.TitleAm : item.TitleEn;
            var titleText = MakeText(title, 12.5, Pal.Ink, FontWeights.SemiBold, _ethiopicFont, wrap: true, lineHeight: 20);
            titleText.Margin = new Thickness(0, 1, 0, 0);
            sp.Children.Add(titleText);
        }
        else
        {
            var title = MakeText(item.TitleEn, 12.5, Pal.Ink, FontWeights.SemiBold, wrap: true, lineHeight: 17);
            title.Margin = new Thickness(0, 1, 0, 0);
            sp.Children.Add(title);
            if (!string.IsNullOrEmpty(item.TitleAm))
            {
                sp.Children.Add(new TextBlock
                {
                    Text = item.TitleAm, FontFamily = _ethiopicFont, FontSize = 12.5, Foreground = Pal.EthiopicInk,
                    TextWrapping = TextWrapping.Wrap, LineHeight = 19, LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    Margin = new Thickness(0, 1, 0, 0),
                });
            }
        }
        Grid.SetColumn(sp, 1);
        grid.Children.Add(sp);

        button.Content = grid;
        button.Click += (_, _) =>
        {
            SelectDate(item.Date);
            DayTab.IsChecked = true;
        };
        return button;
    }

    // =====================================================================
    // Rollover, about, links
    // =====================================================================

    private void CheckDateRollover()
    {
        var now = DateOnly.FromDateTime(DateTime.Today);
        if (now == _today) return;

        var old = _today;
        _today = now;
        _upcomingBuilt = false;
        UpdateHeaderToday();

        if (_selectedDate == old)
        {
            SelectDate(_today);
        }
        else
        {
            foreach (var cv in _cells.Values) ApplyCellStyle(cv);
            UpdateSidebar();
        }
    }

    private void AboutButton_Click(object sender, RoutedEventArgs e)
    {
        if (_aboutWindow is { IsLoaded: true })
        {
            _aboutWindow.Activate();
            return;
        }
        var window = new AboutWindow { Owner = this };
        window.Closed += (_, _) => _aboutWindow = null;
        _aboutWindow = window;
        window.Show();
    }

    private void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            ShowInfo(Loc.T($"Could not open the link:\n{url}\n\n{ex.Message}", $"ማገናኛውን መክፈት አልተቻለም፦\n{url}\n\n{ex.Message}"),
                Loc.T("Seneksar", "ስንክሳር"), MessageBoxImage.Warning);
        }
    }

    private void ShowInfo(string text, string title, MessageBoxImage icon)
    {
        if (IsVisible) MessageBox.Show(this, text, title, MessageBoxButton.OK, icon);
        else MessageBox.Show(text, title, MessageBoxButton.OK, icon);
    }

    // =====================================================================
    // Small UI factories
    // =====================================================================

    private TextBlock MakeText(string text, double size, Brush fg, FontWeight? weight = null, FontFamily? family = null,
        bool wrap = false, double? lineHeight = null)
    {
        var tb = new TextBlock
        {
            Text = text,
            FontSize = size,
            Foreground = fg,
            FontFamily = family ?? _uiFont,
            FontWeight = weight ?? FontWeights.Normal,
            TextWrapping = wrap ? TextWrapping.Wrap : TextWrapping.NoWrap,
        };
        if (lineHeight.HasValue)
        {
            tb.LineHeight = lineHeight.Value;
            tb.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
        }
        return tb;
    }

    /// <summary>Small luminous dot followed by a compact bold label.</summary>
    private StackPanel MakeTag(string text, Brush color, double fontSize = 8.5, Thickness? margin = null)
    {
        bool am = Loc.IsAm;
        var sp = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Margin = margin ?? new Thickness(0),
            VerticalAlignment = VerticalAlignment.Center,
        };
        sp.Children.Add(new Border
        {
            Width = 6,
            Height = 6,
            CornerRadius = new CornerRadius(3),
            Background = color,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 5, 0),
        });
        sp.Children.Add(new TextBlock
        {
            Text = text,
            FontFamily = am ? _ethiopicFont : _uiFont,
            FontSize = fontSize,
            FontWeight = FontWeights.SemiBold,
            Foreground = color,
        });
        return sp;
    }

    /// <summary>Hero status chip: a softly tinted rounded badge with a coloured dot and label.</summary>
    private StackPanel MakeHeroBadge(string text, Brush fg)
    {
        var am = Loc.IsAm;
        var row = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
        };
        row.Children.Add(new Border
        {
            Width = 6,
            Height = 6,
            CornerRadius = new CornerRadius(3),
            Background = fg,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 6, 0),
        });
        row.Children.Add(new TextBlock
        {
            Text = text,
            FontFamily = am ? _ethiopicFont : _uiFont,
            FontSize = am ? 10.5 : 10,
            FontWeight = FontWeights.SemiBold,
            Foreground = fg,
        });

        var chip = new Border
        {
            Background = Pal.WithAlpha(fg, 0x22),
            BorderBrush = Pal.WithAlpha(fg, 0x55),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(8, 4, 9, 4),
            Margin = new Thickness(0, 0, 7, 6),
            VerticalAlignment = VerticalAlignment.Center,
            Child = row,
        };

        var host = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        host.Children.Add(chip);
        return host;
    }

    /// <summary>Modern callout: rounded tinted surface with a soft accent border.</summary>
    private static Border MakeCallout(Brush bg, Brush accent, Thickness? padding = null)
    {
        return new Border
        {
            Background = bg,
            BorderBrush = Pal.WithAlpha(accent, 0x66),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(14),
            Padding = padding ?? new Thickness(15, 12, 14, 13),
        };
    }

    private void AddCardTitle(StackPanel sp, string primary, string? secondary, Brush primaryColor, Brush? secondaryColor, double primarySize)
    {
        bool am = Loc.IsAm;
        var p = MakeText(primary, primarySize, primaryColor, FontWeights.Bold, am ? _ethiopicFont : _displayFont,
            wrap: true, lineHeight: am ? primarySize + 8 : primarySize + 5);
        sp.Children.Add(p);
        if (!am && !string.IsNullOrEmpty(secondary))
        {
            var s = MakeText(secondary!, 14, secondaryColor ?? Pal.TealDark, family: _ethiopicFont, wrap: true, lineHeight: 20);
            s.Margin = new Thickness(0, 2, 0, 0);
            sp.Children.Add(s);
        }
    }

    private void AddCardBody(StackPanel sp, string text, double top = 6)
    {
        bool am = Loc.IsAm;
        var body = MakeText(text, 12, Pal.BodyInk, family: am ? _ethiopicFont : _uiFont, wrap: true, lineHeight: am ? 20 : 18);
        body.Margin = new Thickness(0, top, 0, 0);
        sp.Children.Add(body);
    }

    private void AddSectionTitle(StackPanel parent, string title, string? subtitle = null, string? trailing = null, double top = 16)
    {
        bool am = Loc.IsAm;
        var grid = new Grid { Margin = new Thickness(0, top, 0, 9) };
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        left.Children.Add(new Border
        {
            Width = 4, Height = am ? 18 : 16, CornerRadius = new CornerRadius(2), Background = Pal.Gold,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 0, 9, 0),
        });
        left.Children.Add(MakeText(title, am ? 15.5 : 14.5, Pal.Ink, FontWeights.Bold, am ? _ethiopicFont : _displayFont));
        if (!string.IsNullOrEmpty(subtitle))
        {
            left.Children.Add(new TextBlock
            {
                Text = subtitle, FontFamily = _ethiopicFont, FontSize = 13, Foreground = Pal.Teal,
                Margin = new Thickness(7, 2, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            });
        }
        grid.Children.Add(left);

        if (!string.IsNullOrEmpty(trailing))
        {
            var t = MakeText(trailing!, 10.5, Pal.Muted, FontWeights.SemiBold, am ? _ethiopicFont : _uiFont);
            t.HorizontalAlignment = HorizontalAlignment.Right;
            t.VerticalAlignment = VerticalAlignment.Center;
            Grid.SetColumn(t, 1);
            grid.Children.Add(t);
        }
        parent.Children.Add(grid);
    }

    /// <summary>Rounded date tile for list rows: tinted by the event's accent colour.</summary>
    private Border MakeDateBadge(DateOnly date, EthiopianDate eth, Brush accent)
    {
        bool am = Loc.IsAm;
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        var g = MakeText(Loc.GregorianShort(date), am ? 11 : 12, accent, FontWeights.Bold, am ? _ethiopicFont : _displayFont);
        g.HorizontalAlignment = HorizontalAlignment.Center;
        sp.Children.Add(g);
        var e = MakeText(Loc.EthiopicCompact(eth), am ? 10.5 : 9.5, Pal.InkSoft, FontWeights.Medium, am ? _ethiopicFont : _uiFont);
        e.HorizontalAlignment = HorizontalAlignment.Center;
        e.Margin = new Thickness(0, 2, 0, 0);
        sp.Children.Add(e);

        return new Border
        {
            Width = am ? 84 : 66,
            Background = Pal.WithAlpha(accent, 0x1E),
            BorderBrush = Pal.WithAlpha(accent, 0x45),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(4, 7, 4, 7),
            Margin = new Thickness(0, 0, 12, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = sp,
        };
    }
}
