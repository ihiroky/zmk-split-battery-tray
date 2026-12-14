using System.Runtime.InteropServices;

namespace ZmkSplitBattery;

internal sealed class StartupShortcut(string directory, string executable)
{
    private readonly string path = Path.Combine(directory, "ZMK Split Battery Tray.lnk");
    private readonly string legacyPath = Path.Combine(directory, "ZMK Split Battery.lnk");

    public bool Enabled => File.Exists(path) || File.Exists(legacyPath);

    public void SetEnabled(bool enabled)
    {
        if (!enabled)
        {
            if (!Directory.Exists(directory))
                return;
            File.Delete(path);
            File.Delete(legacyPath);
            return;
        }

        Directory.CreateDirectory(directory);
        var shellType = Type.GetTypeFromProgID("WScript.Shell", throwOnError: true)!;
        dynamic shell = Activator.CreateInstance(shellType)!;
        try
        {
            dynamic shortcut = shell.CreateShortcut(path);
            try
            {
                shortcut.TargetPath = executable;
                shortcut.WorkingDirectory = Path.GetDirectoryName(executable);
                shortcut.IconLocation = $"{executable},0";
                shortcut.Description = "Show ZMK split keyboard battery levels";
                shortcut.Save();
            }
            finally
            {
                Marshal.ReleaseComObject(shortcut);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(shell);
        }
        File.Delete(legacyPath);
    }
}
