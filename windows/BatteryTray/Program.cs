namespace ZmkSplitBattery;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var instance = new Mutex(true, @"Local\ZmkSplitBatteryTray", out var firstInstance);
        if (!firstInstance)
            return;

        try
        {
            ApplicationConfiguration.Initialize();
            SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
            using var tray = new TrayApplication();
            Application.Run(tray);
        }
        finally
        {
            instance.ReleaseMutex();
        }
    }
}
