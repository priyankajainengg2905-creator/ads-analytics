using Ads.Analytics.Api.Contracts;
using Ads.Analytics.Api.Domain;

namespace Ads.Analytics.Api.Insights;

public interface IInsightsService
{
    Task<InsightResponse> GetAsync(
        string tenantId,
        string campaignId,
        InteractionType type,
        InsightQuery query,
        CancellationToken cancellationToken);
}
