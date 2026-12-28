namespace CEI.ReportGenerator.App.Services;

/// <summary>Serializes Overview refreshes while retaining only the newest pending request.</summary>
public sealed class OverviewRefreshCoordinator : IDisposable
{
    private readonly object _sync = new();
    private Action? _cancelActive;
    private Func<long, CancellationToken, Task>? _pending;
    private long _generation;
    private bool _workerRunning;
    private bool _disposed;

    public long Enqueue(Func<long, CancellationToken, Task> refresh)
    {
        ArgumentNullException.ThrowIfNull(refresh);
        lock (_sync)
        {
            ThrowIfDisposed();
            var generation = ++_generation;
            _cancelActive?.Invoke();
            _pending = refresh;
            if (!_workerRunning)
            {
                _workerRunning = true;
                _ = RunPendingAsync();
            }

            return generation;
        }
    }

    public bool IsCurrent(long generation)
    {
        lock (_sync) return !_disposed && generation == _generation;
    }

    public void Cancel()
    {
        lock (_sync)
        {
            _generation++;
            _pending = null;
            _cancelActive?.Invoke();
        }
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            _pending = null;
            _cancelActive?.Invoke();
        }
    }

    private async Task RunPendingAsync()
    {
        while (true)
        {
            Func<long, CancellationToken, Task>? refresh;
            CancellationTokenSource cancellation;
            long generation;
            lock (_sync)
            {
                if (_disposed || _pending is null)
                {
                    _workerRunning = false;
                    _cancelActive = null;
                    return;
                }

                refresh = _pending;
                _pending = null;
                generation = _generation;
                cancellation = new CancellationTokenSource();
                _cancelActive = cancellation.Cancel;
            }

            try
            {
                await refresh(generation, cancellation.Token);
            }
            catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
            {
                // The latest request, if any, is picked up by the same worker.
            }
            finally
            {
                lock (_sync)
                {
                    cancellation.Dispose();
                    _cancelActive = null;
                }
            }
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(OverviewRefreshCoordinator));
    }
}
