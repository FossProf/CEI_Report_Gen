namespace CEI.ReportGenerator.App.Services;

public sealed class OverviewRefreshCoordinator : IDisposable
{
    private readonly object _sync = new();
    private CancellationTokenSource? _activeCancellation;
    private long _generation;
    private bool _disposed;

    public RefreshLease Begin()
    {
        lock (_sync)
        {
            ThrowIfDisposed();
            _activeCancellation?.Cancel();
            _activeCancellation?.Dispose();
            _activeCancellation = new CancellationTokenSource();
            return new RefreshLease(this, ++_generation, _activeCancellation.Token);
        }
    }

    public bool IsCurrent(long generation)
    {
        lock (_sync)
        {
            return !_disposed && generation == _generation;
        }
    }

    public void Cancel()
    {
        lock (_sync)
        {
            _activeCancellation?.Cancel();
            _generation++;
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            _activeCancellation?.Cancel();
            _activeCancellation?.Dispose();
            _activeCancellation = null;
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(OverviewRefreshCoordinator));
    }

    public sealed record RefreshLease(OverviewRefreshCoordinator Owner, long Generation, CancellationToken CancellationToken)
    {
        public bool IsCurrent => Owner.IsCurrent(Generation);
    }
}
