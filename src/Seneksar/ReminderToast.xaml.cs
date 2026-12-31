using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Seneksar.Ui;
using Forms = System.Windows.Forms;

namespace Seneksar;

/// <summary>Borderless, topmost desktop alert used for reminder messages.</summary>
public partial class ReminderToast : Window
{
    private readonly DispatcherTimer _timer = new();
    private readonly ReminderMessage _message;
    private readonly FontFamily _uiFont;
    private readonly FontFamily _ethiopicFont;

    public event Action? OpenRequested;

    public ReminderToast(ReminderMessage message)
    {
        InitializeComponent();
        _message = message;
        _uiFont = (FontFamily)FindResource("UiFont");
        _ethiopicFont = (FontFamily)FindResource("EthiopicFont");

        BuildLines();
        ApplyLanguage();

        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            Close();
        };
        _timer.Interval = TimeSpan.FromSeconds(message.Kind == "morning" ? 26 : 16);
        _timer.Start();

        Loaded += (_, _) => { PositionOnWorkArea(); _timer.Start(); };
        SizeChanged += (_, _) => PositionOnWorkArea();
        SourceInitialized += (_, _) => PositionOnWorkArea();
        Closed += (_, _) => _timer.Stop();
    }

    private void BuildLines()
    {
        LinesPanel.Children.Clear();
        bool am = Loc.IsAm;
        for (int i = 0; i < _message.Lines.Count; i++)
        {
            string line = _message.Lines[i];
            var tb = new TextBlock
            {
                Text = line,
                TextWrapping = TextWrapping.Wrap,
                FontFamily = am ? _ethiopicFont : _uiFont,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
            };

            if (i == 0)
            {
                tb.FontSize = am ? 15 : 14;
                tb.FontWeight = FontWeights.SemiBold;
                tb.Foreground = Pal.TealDark;
                tb.LineHeight = am ? 23 : 20;
            }
            else if (i == 1)
            {
                tb.FontSize = am ? 11.5 : 11.5;
                tb.Foreground = Pal.Muted;
                tb.LineHeight = am ? 18 : 16;
                tb.Margin = new Thickness(0, 1, 0, 0);
            }
            else
            {
                tb.FontSize = am ? 13 : 12.5;
                tb.Foreground = Pal.BodyInk;
                tb.LineHeight = am ? 21 : 18;
                tb.Margin = new Thickness(0, i == 2 ? 8 : 2, 0, 0);
            }
            LinesPanel.Children.Add(tb);
        }
    }

    public void ApplyLanguage()
    {
        bool am = Loc.IsAm;
        var locFont = am ? _ethiopicFont : _uiFont;

        Kicker.Text = Loc.T("SENEKSAR · REMINDER", "ስንክሳር · ማስታወሻ");
        Kicker.FontFamily = locFont;
        Kicker.FontSize = am ? 10.5 : 9.5;

        TitleText.FontFamily = am ? _ethiopicFont : (FontFamily)FindResource("DisplayFont");
        TitleText.FontSize = am ? 19 : 18;
        if (TitleText.Text != _message.Title) TitleText.Text = _message.Title;

        OpenButton.Content = Loc.T("Open today", "ዛሬን ክፈት");
        OpenButton.FontFamily = locFont;
        OpenButton.FontSize = am ? 12.5 : 12;
        DismissButton.Content = Loc.T("Dismiss", "አስወግድ");
        DismissButton.FontFamily = locFont;
        DismissButton.FontSize = am ? 12 : 11.5;
        CloseButton.ToolTip = Loc.T("Dismiss", "አስወግድ");
    }

    private Rect GetWorkAreaDip()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return SystemParameters.WorkArea;
            var wa = Forms.Screen.FromHandle(hwnd).WorkingArea;
            var dpi = VisualTreeHelper.GetDpi(this);
            return new Rect(wa.Left / dpi.DpiScaleX, wa.Top / dpi.DpiScaleY, wa.Width / dpi.DpiScaleX, wa.Height / dpi.DpiScaleY);
        }
        catch
        {
            return SystemParameters.WorkArea;
        }
    }

    private void PositionOnWorkArea()
    {
        if (!IsLoaded) return;
        var wa = GetWorkAreaDip();
        double w = ActualWidth > 0 ? ActualWidth : Width;
        double h = ActualHeight > 0 ? ActualHeight : 0;
        Left = Math.Max(wa.Left, wa.Right - w - 4);
        Top = Math.Max(wa.Top, wa.Bottom - h - 4);
    }

    private void Toast_MouseEnter(object sender, MouseEventArgs e) => _timer.Stop();

    private void Toast_MouseLeave(object sender, MouseEventArgs e)
    {
        _timer.Stop();
        _timer.Interval = TimeSpan.FromSeconds(5);
        _timer.Start();
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        OpenRequested?.Invoke();
        Close();
    }

    private void Dismiss_Click(object sender, RoutedEventArgs e) => Close();
}
