using Ads.Analytics.Api.Domain;

namespace Ads.Analytics.Api.Storage;

public interface IAggregateStore
{
    Task<AggregateResult> QueryAsync(AggregateQuery query, CancellationToken cancellationToken);
}

public sealed record AggregateQuery(
    string TenantId,
    string CampaignId,
    InteractionType Type,
    DateTimeOffset From,
    DateTimeOffset To);

public sealed record AggregateResult(long Count, long UniqueCustomers, bool Finalized);
