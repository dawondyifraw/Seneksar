using System.Windows;

namespace Seneksar;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Any(a => a.Equals("--selftest", StringComparison.OrdinalIgnoreCase)))
        {
            int code = SelfTest.Run();
            Shutdown(code);
            return;
        }

        // Apply the saved language before any window is created so startup text,
        // the tray icon and the calendar grid are all built in the right language.
        var settings = SettingsStore.Load();
        settings.Normalize();
        Loc.SetLanguage(settings.Language, notify: false);

        var window = new MainWindow();
        MainWindow = window;
        window.Show();

        // Diagnostic: render the live window offscreen to a PNG and exit (used by UI checks).
        int shotIndex = Array.FindIndex(e.Args, a => a.Equals("--ui-snapshot", StringComparison.OrdinalIgnoreCase));
        if (shotIndex >= 0 && shotIndex + 1 < e.Args.Length)
        {
            int monthArg = Array.FindIndex(e.Args, a => a.Equals("--month", StringComparison.OrdinalIgnoreCase));
            if (monthArg >= 0 && monthArg + 1 < e.Args.Length && int.TryParse(e.Args[monthArg + 1], out int month))
            {
                window.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, new Action(() =>
                {
                    if (window.FindName("MonthChipsPanel") is System.Windows.Controls.Panel chips)
                        foreach (var chip in chips.Children.OfType<System.Windows.Controls.RadioButton>())
                            if (chip.Tag is int m && m == month) chip.IsChecked = true;
                }));
            }
            window.RenderToPng(e.Args[shotIndex + 1]);
        }
    }
}
