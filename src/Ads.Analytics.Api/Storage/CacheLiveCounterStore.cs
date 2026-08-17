using Ads.Analytics.Api.Domain;
using Ads.Analytics.Api.Insights;
using Microsoft.Extensions.Options;

namespace Ads.Analytics.Api.Storage;

public sealed class CacheLiveCounterStore : ILiveCounterStore
{
    private readonly ICacheClient cache;
    private readonly TimeSpan ttl;

    public CacheLiveCounterStore(ICacheClient cache, IOptions<InsightsOptions> options)
    {
        this.cache = cache;
        ttl = TimeSpan.FromSeconds(options.Value.LiveCacheTtlSeconds);
    }

    public async Task<LiveCounter?> GetAsync(
        string tenantId,
        string campaignId,
        InteractionType type,
        CancellationToken cancellationToken)
    {
        var total = await cache.GetAsync(TotalKey(tenantId, campaignId, type), cancellationToken);
        if (total is null)
        {
            return null;
        }

        var unique = await cache.GetAsync(UniqueKey(tenantId, campaignId, type), cancellationToken);
        return new LiveCounter(total.Value, unique ?? 0);
    }

    public async Task SetAsync(
        string tenantId,
        string campaignId,
        InteractionType type,
        LiveCounter counter,
        CancellationToken cancellationToken)
    {
        await cache.SetAsync(TotalKey(tenantId, campaignId, type), counter.Count, ttl, cancellationToken);
        await cache.SetAsync(UniqueKey(tenantId, campaignId, type), counter.UniqueCustomers, ttl, cancellationToken);
    }

    private static string TotalKey(string tenantId, string campaignId, InteractionType type)
    {
        return $"live:{{{tenantId}:{campaignId}}}:{InteractionTypes.ToWireValue(type)}";
    }

    private static string UniqueKey(string tenantId, string campaignId, InteractionType type)
    {
        return $"uniq:{{{tenantId}:{campaignId}}}:{InteractionTypes.ToWireValue(type)}";
    }
}
