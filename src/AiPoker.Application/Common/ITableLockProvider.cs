using System.Collections.Concurrent;

namespace AiPoker.Application.Common;

/// <summary>
/// Serialises changes to one table inside this process so actions are applied strictly in order. Table rows also
/// carry an optimistic concurrency token, so running more than one server stays safe.
/// </summary>
public interface ITableLockProvider
{
    Task<IDisposable> AcquireAsync(Guid tableId, CancellationToken cancellationToken);
}

public sealed class InProcessTableLockProvider : ITableLockProvider
{
    private readonly ConcurrentDictionary<Guid, SemaphoreSlim> _locks = new();

    public async Task<IDisposable> AcquireAsync(Guid tableId, CancellationToken cancellationToken)
    {
        var semaphore = _locks.GetOrAdd(tableId, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(cancellationToken);
        return new Releaser(semaphore);
    }

    private sealed class Releaser : IDisposable
    {
        private SemaphoreSlim? _semaphore;

        public Releaser(SemaphoreSlim semaphore)
        {
            _semaphore = semaphore;
        }

        public void Dispose()
        {
            Interlocked.Exchange(ref _semaphore, null)?.Release();
        }
    }
}
