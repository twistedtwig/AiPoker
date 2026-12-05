namespace AiPoker.Application.Common;

/// <summary>
/// Serialises changes to one table inside this process so actions are applied strictly in order. Table rows also
/// carry an optimistic concurrency token, so running more than one server stays safe.
/// </summary>
public interface ITableLockProvider
{
    Task<IDisposable> AcquireAsync(Guid tableId, CancellationToken cancellationToken);
}
