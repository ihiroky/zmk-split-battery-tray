using System.Runtime.InteropServices;

namespace ZmkSplitBattery;

internal static class BatteryBarsIcon
{
    private const int GridSize = 16;
    private const int Steps = 10;
    private static readonly Color TrackColor = Color.FromArgb(32, 33, 36);
    private static readonly Color FillColor = Color.FromArgb(94, 224, 174);

    public static int? GetStep(int? level) => level switch
    {
        null => null,
        0 => 0,
        100 => Steps,
        int percent => Math.Clamp((percent + 5) / 10, 1, Steps - 1)
    };

    public static Icon Create(int? left, int? right)
    {
        var size = SystemInformation.SmallIconSize;
        using var bitmap = new Bitmap(size.Width, size.Height);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.ScaleTransform(size.Width / (float)GridSize, size.Height / (float)GridSize);
            using var track = new SolidBrush(TrackColor);
            using var fill = new SolidBrush(FillColor);
            DrawBar(graphics, track, fill, 0, left);
            DrawBar(graphics, track, fill, 9, right);
        }

        var handle = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(handle);
            return (Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    private static void DrawBar(Graphics graphics, Brush track, Brush fill, int x, int? step)
    {
        const int top = 3;
        graphics.FillRectangle(track, x, top - 2, 7, Steps + 4);
        graphics.FillRectangle(Brushes.White, x + 1, top - 1, 5, Steps + 2);
        graphics.FillRectangle(track, x + 2, top, 3, Steps);

        if (step is null)
            graphics.FillRectangle(Brushes.White, x + 2, top + Steps / 2, 3, 1);
        else if (step.Value > 0)
            graphics.FillRectangle(fill, x + 2, top + Steps - step.Value, 3, step.Value);
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr handle);
}
