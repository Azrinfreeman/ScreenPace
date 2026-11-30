using ScreenPace;
using ScreenPace.Services;

internal static class Program
{
    public const string ShowEventName = @"Local\ScreenPace.ShowWindow";

    [STAThread]
    private static void Main(string[] args)
    {
        using var mutex = new Mutex(true, @"Local\ScreenPace.SingleInstance", out bool first);
        if (!first)
        {
            // Already running: ask the existing instance to bring its window forward.
            try { using var ev = EventWaitHandle.OpenExisting(ShowEventName); ev.Set(); } catch { }
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // Keep the old mutex reserved so either version can prevent concurrent display control.
        using var legacyMutex = new Mutex(false, UpgradeMigration.LegacyMutexName, out bool legacyNameAvailable);
        if (!legacyNameAvailable)
        {
            MessageBox.Show("HzSwitcher is still running. Exit it from its notification area menu, then open ScreenPace again.",
                "ScreenPace", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        UpgradeMigration.Run(appData, Application.ExecutablePath);

        // A bug should be logged, not silently kill the tray app.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => Log.Write("Unhandled UI exception: " + e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Log.Write("Fatal exception: " + e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => { Log.Write("Unobserved task exception: " + e.Exception); e.SetObserved(); };

        Application.Run(new TrayApp(args.Contains("--minimized")));
    }
}
