using System.Runtime.CompilerServices;
using HidSharp;

namespace ZmkSplitBattery;

public enum ConnectionState
{
    Searching,
    WaitingForReport,
    Receiving,
    OpenFailed
}

public sealed record BatteryStatus(ConnectionState State, int? Left = null, int? Right = null)
{
    public string Description => State switch
    {
        ConnectionState.Searching => "Searching for dongle…",
        ConnectionState.WaitingForReport => "Dongle connected, waiting for battery data…",
        ConnectionState.Receiving => "Dongle connected",
        ConnectionState.OpenFailed => "Could not open battery interface",
        _ => throw new InvalidOperationException()
    };

    public string FormatLevels(bool swap = false)
    {
        return swap
            ? $"L {FormatLevel(Right)} / R {FormatLevel(Left)}"
            : $"L {FormatLevel(Left)} / R {FormatLevel(Right)}";
    }

    private static string FormatLevel(int? value) => value is int level ? $"{level}%" : "—";
}

public static class BatteryMonitor
{
    private const int VendorId = 0x1D50;
    private const int ProductId = 0x615E;
    // HidSharp combines the usage page and usage into one value.
    private const uint BatteryUsage = 0xFF000001;
    private const byte ReportId = 0x01;
    private const int ReportLength = 3;
    private const int RetryMilliseconds = 2000;

    public static async IAsyncEnumerable<BatteryStatus> Watch(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var previous = new BatteryStatus(ConnectionState.Searching);
        yield return previous;

        while (!cancellationToken.IsCancellationRequested)
        {
            var device = FindDevice();
            var current = new BatteryStatus(ConnectionState.Searching);
            if (device is not null && device.TryOpen(out HidStream stream))
            {
                using (stream)
                {
                    previous = new BatteryStatus(ConnectionState.WaitingForReport);
                    yield return previous;
                    stream.ReadTimeout = RetryMilliseconds;
                    var buffer = new byte[ReportLength];

                    while (!cancellationToken.IsCancellationRequested && TryRead(stream, buffer, out var status))
                    {
                        if (status is not null && status != previous)
                        {
                            previous = status;
                            yield return status;
                        }
                    }
                }
            }
            else if (device is not null)
            {
                current = new BatteryStatus(ConnectionState.OpenFailed);
            }

            if (cancellationToken.IsCancellationRequested)
                yield break;

            if (current != previous)
            {
                previous = current;
                yield return current;
            }

            await Task.Delay(RetryMilliseconds, cancellationToken).ConfigureAwait(false);
        }
    }

    private static HidDevice? FindDevice()
    {
        foreach (var device in DeviceList.Local.GetHidDevices(VendorId, ProductId))
        {
            try
            {
                if (device.GetMaxInputReportLength() == ReportLength &&
                    device.GetReportDescriptor().DeviceItems.Any(
                        item => item.Usages.GetAllValues().Contains(BatteryUsage)))
                {
                    return device;
                }
            }
            catch (IOException)
            {
                // A device may disappear while its descriptor is being read.
            }
            catch (UnauthorizedAccessException)
            {
                // Other collections on the same dongle may be reserved by Windows.
            }
        }

        return null;
    }

    private static bool TryRead(HidStream stream, byte[] buffer, out BatteryStatus? status)
    {
        status = null;

        try
        {
            var length = stream.Read(buffer, 0, buffer.Length);
            if (length == ReportLength && buffer[0] == ReportId)
                status = new BatteryStatus(ConnectionState.Receiving, Decode(buffer[1]), Decode(buffer[2]));

            return length > 0;
        }
        catch (TimeoutException)
        {
            // Silence is normal between battery events, so check for removal independently.
            return DeviceList.Local.GetHidDevices(VendorId, ProductId)
                .Any(device => device.DevicePath == stream.Device.DevicePath);
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static int? Decode(byte value) => value <= 100 ? value : null;
}
