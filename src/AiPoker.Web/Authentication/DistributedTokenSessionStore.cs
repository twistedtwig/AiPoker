using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace AiPoker.Web.Authentication;

/// <summary>
/// Keeps token sessions in <see cref="IDistributedCache"/> (in-memory by default; register Redis or SQL Server
/// cache for several web servers).
/// </summary>
public sealed class DistributedTokenSessionStore : ITokenSessionStore
{
    private const string KeyPrefix = "aipoker-web-tokens:";
    private static readonly TimeSpan SlidingExpiration = TimeSpan.FromDays(14);

    private readonly IDistributedCache _cache;

    public DistributedTokenSessionStore(IDistributedCache cache)
    {
        _cache = cache;
    }

    public async Task<TokenSet?> GetAsync(string sessionKey, CancellationToken cancellationToken)
    {
        var bytes = await _cache.GetAsync(KeyPrefix + sessionKey, cancellationToken);
        return bytes is null ? null : JsonSerializer.Deserialize<TokenSet>(bytes);
    }

    public Task SetAsync(string sessionKey, TokenSet tokens, CancellationToken cancellationToken)
    {
        var options = new DistributedCacheEntryOptions { SlidingExpiration = SlidingExpiration };
        return _cache.SetAsync(KeyPrefix + sessionKey, JsonSerializer.SerializeToUtf8Bytes(tokens), options, cancellationToken);
    }

    public Task RemoveAsync(string sessionKey, CancellationToken cancellationToken)
    {
        return _cache.RemoveAsync(KeyPrefix + sessionKey, cancellationToken);
    }
}
