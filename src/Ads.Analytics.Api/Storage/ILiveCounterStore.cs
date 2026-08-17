using Ads.Analytics.Api.Domain;

namespace Ads.Analytics.Api.Storage;

public interface ILiveCounterStore
{
    Task<LiveCounter?> GetAsync(string tenantId, string campaignId, InteractionType type, CancellationToken cancellationToken);

    Task SetAsync(string tenantId, string campaignId, InteractionType type, LiveCounter counter, CancellationToken cancellationToken);
}

public sealed record LiveCounter(long Count, long UniqueCustomers);
