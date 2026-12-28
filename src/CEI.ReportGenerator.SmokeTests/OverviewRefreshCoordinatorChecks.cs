using CEI.ReportGenerator.App.Services;
using static CompatibilityChecks;

internal static class OverviewRefreshCoordinatorChecks
{
    public static void Run()
    {
        using var coordinator = new OverviewRefreshCoordinator();
        var firstStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseFirst = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var secondRan = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstGeneration = coordinator.Enqueue(async (_, token) =>
        {
            firstStarted.SetResult();
            await releaseFirst.Task.WaitAsync(token);
        });
        firstStarted.Task.GetAwaiter().GetResult();
        var secondGeneration = coordinator.Enqueue((_, _) =>
        {
            secondRan.SetResult();
            return Task.CompletedTask;
        });
        Assert(secondGeneration > firstGeneration, "new refresh receives a newer generation");
        releaseFirst.SetResult();
        secondRan.Task.GetAwaiter().GetResult();
        Assert(!coordinator.IsCurrent(firstGeneration) && coordinator.IsCurrent(secondGeneration), "only the latest completion may publish");

        var shutdownStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var shutdownRelease = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        coordinator.Enqueue(async (_, token) =>
        {
            shutdownStarted.SetResult();
            await shutdownRelease.Task.WaitAsync(token);
        });
        shutdownStarted.Task.GetAwaiter().GetResult();
        coordinator.Cancel();
        coordinator.Dispose();
        shutdownRelease.SetResult();
        Assert(!coordinator.IsCurrent(secondGeneration), "shutdown prevents publication");
        var rejected = false;
        try { coordinator.Enqueue((_, _) => Task.CompletedTask); }
        catch (ObjectDisposedException) { rejected = true; }
        Assert(rejected, "shutdown starts no new enumeration");
    }

}
