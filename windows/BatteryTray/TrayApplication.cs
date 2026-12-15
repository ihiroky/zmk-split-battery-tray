using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ZmkSplitBattery;

internal sealed class TrayApplication : ApplicationContext
{
    private const string SettingsKey = @"HKEY_CURRENT_USER\Software\ZmkSplitBatteryTray";
    private const string SwapSetting = "SwapLeftRight";

    private readonly CancellationTokenSource cancellation = new();
    private readonly ContextMenuStrip menu = new();
    private readonly ToolStripMenuItem description = new() { Enabled = false };
    private readonly ToolStripMenuItem levels = new() { Enabled = false };
    private readonly ToolStripMenuItem swap = new("Swap left and right") { CheckOnClick = true };
    private readonly ToolStripMenuItem autoStart = new("Start at sign-in");
    private readonly StartupShortcut startup = new(
        Environment.GetFolderPath(Environment.SpecialFolder.Startup, Environment.SpecialFolderOption.DoNotVerify),
        Application.ExecutablePath);
    private readonly Icon batteryIcon = new(typeof(TrayApplication), "Battery.ico");
    private readonly NotifyIcon icon;
    private readonly Task monitor;
    private BatteryStatus status = new(ConnectionState.Searching);
    private (BatteryBarsIcon.Bar? Left, BatteryBarsIcon.Bar? Right)? displayedBars;
    private Icon? barsIcon;
    private bool exiting;

    public TrayApplication()
    {
        swap.Checked = Registry.GetValue(SettingsKey, SwapSetting, 0) is 1;
        swap.CheckedChanged += (_, _) =>
        {
            Registry.SetValue(SettingsKey, SwapSetting, swap.Checked ? 1 : 0, RegistryValueKind.DWord);
            Refresh();
        };

        var exit = new ToolStripMenuItem("Exit");
        exit.Click += async (_, _) => await ExitAsync();
        autoStart.Click += (_, _) => ToggleStartup();
        menu.Opening += (_, _) => autoStart.Checked = startup.Enabled;
        menu.Items.AddRange([description, levels, new ToolStripSeparator(), swap, autoStart, exit]);

        icon = new NotifyIcon
        {
            Icon = batteryIcon,
            ContextMenuStrip = menu
        };
        icon.MouseClick += (_, args) =>
        {
            if (args.Button == MouseButtons.Left)
                menu.Show(Cursor.Position);
        };
        Refresh();
        icon.Visible = true;

        IProgress<BatteryStatus> progress = new Progress<BatteryStatus>(snapshot =>
        {
            if (exiting)
                return;
            status = snapshot;
            Refresh();
        });
        monitor = Task.Run(() => MonitorAsync(progress));
    }

    private async Task MonitorAsync(IProgress<BatteryStatus> progress)
    {
        try
        {
            await foreach (var snapshot in BatteryMonitor.Watch(cancellation.Token))
                progress.Report(snapshot);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
    }

    private void Refresh()
    {
        description.Text = status.Description;
        levels.Text = status.FormatLevels(swap.Checked);
        icon.Text = $"ZMK Split Battery Tray | {levels.Text}";

        var (left, right) = swap.Checked ? (status.Right, status.Left) : (status.Left, status.Right);
        (BatteryBarsIcon.Bar? Left, BatteryBarsIcon.Bar? Right)? bars = status.State == ConnectionState.Receiving
            ? (BatteryBarsIcon.GetBar(left), BatteryBarsIcon.GetBar(right))
            : null;
        if (bars == displayedBars)
            return;

        var nextIcon = bars is { } nextBars
            ? BatteryBarsIcon.Create(nextBars.Left, nextBars.Right)
            : null;
        icon.Icon = nextIcon ?? batteryIcon;
        barsIcon?.Dispose();
        barsIcon = nextIcon;
        displayedBars = bars;
    }

    private void ToggleStartup()
    {
        try
        {
            startup.SetEnabled(!startup.Enabled);
            autoStart.Checked = startup.Enabled;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or COMException)
        {
            MessageBox.Show(error.Message, "Could not change startup setting",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task ExitAsync()
    {
        if (exiting)
            return;
        exiting = true;
        icon.Visible = false;
        cancellation.Cancel();
        await monitor;
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            cancellation.Cancel();
            icon.Dispose();
            barsIcon?.Dispose();
            batteryIcon.Dispose();
            menu.Dispose();
            cancellation.Dispose();
        }
        base.Dispose(disposing);
    }
}
