using System.Runtime.InteropServices;

namespace ZmkSplitBattery;

internal static class BatteryBarsIcon
{
    private const int GridSize = 16;
    private const int Steps = 10;
    private static readonly Color TrackColor = Color.FromArgb(32, 33, 36);
    private static readonly Color GreenFill = Color.FromArgb(94, 224, 174);
    private static readonly Color YellowFill = Color.FromArgb(255, 214, 79);
    private static readonly Color RedFill = Color.FromArgb(255, 99, 99);

    public readonly record struct Bar(int Height, Color Fill);

    public static Bar? GetBar(int? level)
    {
        if (level is not int percent)
            return null;

        var height = percent == 100 ? Steps : Math.Clamp((percent + 5) / 10, 1, Steps - 1);
        var fill = percent switch
        {
            < 20 => RedFill,
            < 40 => YellowFill,
            _ => GreenFill
        };
        return new Bar(height, fill);
    }

    public static Icon Create(Bar? left, Bar? right)
    {
        var size = SystemInformation.SmallIconSize;
        using var bitmap = new Bitmap(size.Width, size.Height);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.ScaleTransform(size.Width / (float)GridSize, size.Height / (float)GridSize);
            using var track = new SolidBrush(TrackColor);
            DrawBar(graphics, track, 0, left);
            DrawBar(graphics, track, 9, right);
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

    private static void DrawBar(Graphics graphics, Brush track, int x, Bar? bar)
    {
        const int top = 3;
        graphics.FillRectangle(track, x, top - 2, 7, Steps + 4);
        graphics.FillRectangle(Brushes.White, x + 1, top - 1, 5, Steps + 2);
        graphics.FillRectangle(track, x + 2, top, 3, Steps);

        if (bar is { } value)
        {
            using var fill = new SolidBrush(value.Fill);
            graphics.FillRectangle(fill, x + 2, top + Steps - value.Height, 3, value.Height);
        }
        else
            graphics.FillRectangle(Brushes.White, x + 2, top + Steps / 2, 3, 1);
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr handle);
}
