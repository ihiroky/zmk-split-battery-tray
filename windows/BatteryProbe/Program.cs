using ZmkSplitBattery;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, args) =>
{
    args.Cancel = true;
    cancellation.Cancel();
};

try
{
    await foreach (var status in BatteryMonitor.Watch(cancellation.Token))
        Console.WriteLine($"{status.Description} | {status.FormatLevels()}");
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
}
