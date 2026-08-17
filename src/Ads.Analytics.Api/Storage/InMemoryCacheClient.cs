using System.Collections.Concurrent;

namespace Ads.Analytics.Api.Storage;

public sealed class InMemoryCacheClient : ICacheClient
{
    private sealed record Entry(long Value, DateTimeOffset ExpiresAt);

    private readonly ConcurrentDictionary<string, Entry> entries = new(StringComparer.Ordinal);
    private readonly TimeProvider clock;

    public InMemoryCacheClient(TimeProvider clock)
    {
        this.clock = clock;
    }

    public Task<long?> GetAsync(string key, CancellationToken cancellationToken)
    {
        if (!entries.TryGetValue(key, out var entry))
        {
            return Task.FromResult<long?>(null);
        }

        if (entry.ExpiresAt > clock.GetUtcNow())
        {
            return Task.FromResult<long?>(entry.Value);
        }

        entries.TryRemove(key, out _);
        return Task.FromResult<long?>(null);
    }

    public Task SetAsync(string key, long value, TimeSpan expiry, CancellationToken cancellationToken)
    {
        entries[key] = new Entry(value, clock.GetUtcNow().Add(expiry));
        return Task.CompletedTask;
    }
}
