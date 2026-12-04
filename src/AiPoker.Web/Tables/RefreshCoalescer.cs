namespace AiPoker.Web.Tables;

/// <summary>
/// Runs a refresh for a burst of requests without overlapping: requests arriving while one runs cause exactly one
/// more run afterwards.
/// </summary>
public sealed class RefreshCoalescer
{
    private readonly Func<Task> _refreshAsync;
    private readonly Lock _lock = new();
    private bool _isRunning;
    private bool _isPending;

    public RefreshCoalescer(Func<Task> refreshAsync)
    {
        _refreshAsync = refreshAsync;
    }

    public async Task RequestAsync()
    {
        lock (_lock)
        {
            if (_isRunning)
            {
                _isPending = true;
                return;
            }

            _isRunning = true;
        }

        try
        {
            while (true)
            {
                await _refreshAsync();
                lock (_lock)
                {
                    if (!_isPending)
                    {
                        _isRunning = false;
                        return;
                    }

                    _isPending = false;
                }
            }
        }
        catch
        {
            lock (_lock)
            {
                _isRunning = false;
                _isPending = false;
            }

            throw;
        }
    }
}
