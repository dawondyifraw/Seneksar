using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace Seneksar.Ui;

/// <summary>Notification-area icon and localized menu for the always-available widget.</summary>
public sealed class TrayIcon : IDisposable
{
    private static Drawing.FontFamily? _ethiopicFamily;
    private static Drawing.FontFamily? _latinFamily;
    private static readonly List<PrivateFontCollection> FontCollections = new();
    private static readonly List<IntPtr> FontMemory = new();
    private static bool _fontsTried;

    private readonly Forms.NotifyIcon _icon;
    private readonly Forms.ContextMenuStrip _menu;
    private readonly Forms.ToolStripMenuItem _openItem;
    private readonly Forms.ToolStripMenuItem _todayItem;
    private readonly Forms.ToolStripMenuItem _remindersItem;
    private readonly Forms.ToolStripMenuItem _compactItem;
    private readonly Forms.ToolStripMenuItem _topmostItem;
    private readonly Forms.ToolStripMenuItem _startupItem;
    private readonly Forms.ToolStripMenuItem _languageItem;
    private readonly Forms.ToolStripMenuItem _langEnItem;
    private readonly Forms.ToolStripMenuItem _langAmItem;
    private readonly Forms.ToolStripMenuItem _exitItem;
    private bool _disposed;

    public event Action? OpenRequested;
    public event Action? TodayRequested;
    public event Action? ToggleCompactRequested;
    public event Action? ToggleTopmostRequested;
    public event Action? ToggleStartupRequested;
    public event Action? RemindersRequested;
    public event Action<string>? LanguageRequested;
    public event Action? ExitRequested;

    public TrayIcon()
    {
        var renderer = new Forms.ToolStripProfessionalRenderer(new TrayColorTable()) { RoundedEdges = false };
        _menu = new Forms.ContextMenuStrip
        {
            ShowImageMargin = false,
            ShowCheckMargin = true,
            Renderer = renderer,
            BackColor = TrayColorTable.MenuSurface,
            ForeColor = TrayColorTable.MenuText,
            Padding = new Forms.Padding(3, 5, 3, 5),
        };

        _openItem = new Forms.ToolStripMenuItem();
        _openItem.Click += (_, _) => OpenRequested?.Invoke();
        _menu.Items.Add(_openItem);

        _todayItem = new Forms.ToolStripMenuItem();
        _todayItem.Click += (_, _) => TodayRequested?.Invoke();
        _menu.Items.Add(_todayItem);
        _menu.Items.Add(new Forms.ToolStripSeparator());

        _remindersItem = new Forms.ToolStripMenuItem();
        _remindersItem.Click += (_, _) => RemindersRequested?.Invoke();
        _menu.Items.Add(_remindersItem);

        _compactItem = new Forms.ToolStripMenuItem();
        _compactItem.Click += (_, _) => ToggleCompactRequested?.Invoke();
        _menu.Items.Add(_compactItem);

        _topmostItem = new Forms.ToolStripMenuItem();
        _topmostItem.Click += (_, _) => ToggleTopmostRequested?.Invoke();
        _menu.Items.Add(_topmostItem);

        _startupItem = new Forms.ToolStripMenuItem();
        _startupItem.Click += (_, _) => ToggleStartupRequested?.Invoke();
        _menu.Items.Add(_startupItem);

        _languageItem = new Forms.ToolStripMenuItem();
        _langEnItem = new Forms.ToolStripMenuItem();
        _langEnItem.Click += (_, _) => LanguageRequested?.Invoke(Loc.English);
        _langAmItem = new Forms.ToolStripMenuItem();
        _langAmItem.Click += (_, _) => LanguageRequested?.Invoke(Loc.Amharic);
        _languageItem.DropDownItems.Add(_langEnItem);
        _languageItem.DropDownItems.Add(_langAmItem);
        _menu.Items.Add(_languageItem);
        _menu.Items.Add(new Forms.ToolStripSeparator());

        _exitItem = new Forms.ToolStripMenuItem();
        _exitItem.Click += (_, _) => ExitRequested?.Invoke();
        _menu.Items.Add(_exitItem);

        _icon = new Forms.NotifyIcon
        {
            ContextMenuStrip = _menu,
            Visible = true,
        };

        try
        {
            var resource = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/Images/app.ico"));
            if (resource?.Stream is not null)
            {
                using var stream = resource.Stream;
                _icon.Icon = new Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize);
            }
            else
            {
                _icon.Icon = Drawing.SystemIcons.Application;
            }
        }
        catch
        {
            _icon.Icon = Drawing.SystemIcons.Application;
        }

        _icon.MouseUp += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left) OpenRequested?.Invoke();
        };

        ApplyLanguage();
    }

    /// <summary>Loads the bundled Inter and Noto Sans Ethiopic faces for Win32 menus (GDI+ needs its own copy).</summary>
    private static void EnsureFonts()
    {
        if (_fontsTried) return;
        _fontsTried = true;
        _latinFamily = LoadFamily(
            "pack://application:,,,/Assets/Fonts/Inter-Regular.ttf",
            "pack://application:,,,/Assets/Fonts/Inter-Medium.ttf",
            "pack://application:,,,/Assets/Fonts/Inter-SemiBold.ttf",
            "pack://application:,,,/Assets/Fonts/Inter-Bold.ttf");
        _ethiopicFamily = LoadFamily(
            "pack://application:,,,/Assets/Fonts/NotoSansEthiopic-Regular.ttf",
            "pack://application:,,,/Assets/Fonts/NotoSansEthiopic-Medium.ttf",
            "pack://application:,,,/Assets/Fonts/NotoSansEthiopic-SemiBold.ttf",
            "pack://application:,,,/Assets/Fonts/NotoSansEthiopic-Bold.ttf");
    }

    private static Drawing.FontFamily? LoadFamily(params string[] uris)
    {
        try
        {
            var collection = new PrivateFontCollection();
            foreach (var uri in uris)
            {
                var resource = Application.GetResourceStream(new Uri(uri));
                if (resource?.Stream is null) continue;
                byte[] bytes;
                using (var ms = new MemoryStream())
                {
                    using var stream = resource.Stream;
                    stream.CopyTo(ms);
                    bytes = ms.ToArray();
                }
                var memory = Marshal.AllocCoTaskMem(bytes.Length);
                Marshal.Copy(bytes, 0, memory, bytes.Length);
                FontMemory.Add(memory);
                collection.AddMemoryFont(memory, bytes.Length);
            }
            if (collection.Families.Length == 0) return null;
            FontCollections.Add(collection);
            return collection.Families[0];
        }
        catch
        {
            return null;
        }
    }

    private static Drawing.Font MakeFont(float size, Drawing.FontStyle style = Drawing.FontStyle.Regular)
    {
        EnsureFonts();
        var family = Loc.IsAm ? _ethiopicFamily : _latinFamily;
        if (family is not null)
        {
            try { return new Drawing.Font(family, size, style, Drawing.GraphicsUnit.Point); }
            catch { /* fall through to Segoe UI */ }
        }
        return new Drawing.Font("Segoe UI", size, style);
    }

    /// <summary>Re-localizes every entry of the tray menu and the icon tooltip.</summary>
    public void ApplyLanguage()
    {
        if (_disposed) return;
        bool am = Loc.IsAm;
        var regular = MakeFont(10f);
        var bold = MakeFont(10f, Drawing.FontStyle.Bold);

        _openItem.Text = Loc.T("Open Seneksar", "ስንክሳርን ክፈት");
        _openItem.Font = bold;
        _todayItem.Text = Loc.T("Go to today", "ወደ ዛሬ ሂድ");
        _remindersItem.Text = Loc.T("Reminders…", "ማስታወሻዎች…");
        _compactItem.Text = Loc.T("Compact widget", "አነስተኛ መግብር");
        _topmostItem.Text = Loc.T("Always on top", "ሁልጊዜ ከላይ");
        _startupItem.Text = Loc.T("Start with Windows", "ከዊንዶውስ ጋር ጀምር");
        _languageItem.Text = Loc.T("Language", "ቋንቋ");
        _langEnItem.Text = "English";
        _langAmItem.Text = "አማርኛ";
        _exitItem.Text = Loc.T("Exit", "ውጣ");

        foreach (var item in new[] { _openItem, _todayItem, _remindersItem, _compactItem, _topmostItem, _startupItem, _languageItem, _exitItem })
        {
            item.Font = regular;
            item.ForeColor = TrayColorTable.MenuText;
        }
        _openItem.Font = bold;
        _langAmItem.Font = MakeFont(10f);
        _langEnItem.Font = MakeFont(10f);
        _langAmItem.ForeColor = TrayColorTable.MenuText;
        _langEnItem.ForeColor = TrayColorTable.MenuText;
        _menu.BackColor = TrayColorTable.MenuSurface;
        _menu.ForeColor = TrayColorTable.MenuText;

        _langEnItem.Checked = !am;
        _langAmItem.Checked = am;

        _icon.Text = am
            ? "ስንክሳር — የኢትዮጵያ ኦርቶዶክስ ቀን መቁጠሪያ"
            : "Seneksar — Ethiopian Orthodox Calendar";
    }

    public void SetState(bool compact, bool topmost, bool startup)
    {
        if (_disposed) return;
        _compactItem.Checked = compact;
        _topmostItem.Checked = topmost;
        _startupItem.Checked = startup;
    }

    public void ShowBalloon(string title, string text, int timeoutMs = 5000)
    {
        if (_disposed) return;
        try
        {
            _icon.ShowBalloonTip(timeoutMs, title, text, Forms.ToolTipIcon.Info);
        }
        catch
        {
            // Notifications can be disabled by the system; nothing to do.
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        try
        {
            _icon.Visible = false;
            _icon.Dispose();
            _menu.Dispose();
        }
        catch
        {
            // Ignore teardown errors on logout.
        }
    }

    /// <summary>Clean porcelain menu for the Win32 tray popup: periwinkle selection and ink text.</summary>
    private sealed class TrayColorTable : Forms.ProfessionalColorTable
    {
        public static readonly Drawing.Color MenuSurface = Drawing.Color.FromArgb(0xF7, 0xF9, 0xFF);
        public static readonly Drawing.Color MenuText = Drawing.Color.FromArgb(0x17, 0x23, 0x3C);
        private static readonly Drawing.Color SelectBg = Drawing.Color.FromArgb(0xE3, 0xEA, 0xFF);
        private static readonly Drawing.Color SelectBorder = Drawing.Color.FromArgb(0xB9, 0xC9, 0xF5);
        private static readonly Drawing.Color Edge = Drawing.Color.FromArgb(0xCB, 0xD6, 0xEE);

        public override Drawing.Color ToolStripDropDownBackground => MenuSurface;
        public override Drawing.Color MenuBorder => Edge;
        public override Drawing.Color MenuItemBorder => SelectBorder;
        public override Drawing.Color MenuItemSelected => SelectBg;
        public override Drawing.Color MenuItemSelectedGradientBegin => SelectBg;
        public override Drawing.Color MenuItemSelectedGradientEnd => SelectBg;
        public override Drawing.Color MenuItemPressedGradientBegin => SelectBg;
        public override Drawing.Color MenuItemPressedGradientEnd => SelectBg;
        public override Drawing.Color MenuItemPressedGradientMiddle => SelectBg;
        public override Drawing.Color CheckBackground => SelectBg;
        public override Drawing.Color CheckSelectedBackground => SelectBg;
        public override Drawing.Color ImageMarginGradientBegin => MenuSurface;
        public override Drawing.Color ImageMarginGradientMiddle => MenuSurface;
        public override Drawing.Color ImageMarginGradientEnd => MenuSurface;
        public override Drawing.Color SeparatorDark => Edge;
        public override Drawing.Color SeparatorLight => Drawing.Color.White;
    }
}
