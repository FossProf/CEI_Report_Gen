using CEI.ReportGenerator.App.Services;

internal static class OverviewRefreshCoordinatorChecks
{
    public static void Run()
    {
        using var coordinator = new OverviewRefreshCoordinator();
        var first = coordinator.Begin();
        var second = coordinator.Begin();
        Assert(first.CancellationToken.IsCancellationRequested, "new refresh cancels the superseded refresh");
        Assert(!first.IsCurrent && second.IsCurrent, "only the newest refresh may publish results");
        coordinator.Cancel();
        Assert(second.CancellationToken.IsCancellationRequested && !second.IsCurrent, "explicit cancellation prevents stale publication");
        coordinator.Dispose();
        Assert(!second.IsCurrent, "disposed coordinator rejects result publication");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("FAIL: " + message);
        Console.WriteLine("PASS: " + message);
    }
}
