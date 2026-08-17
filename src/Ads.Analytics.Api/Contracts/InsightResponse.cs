namespace Ads.Analytics.Api.Contracts;

public sealed record InsightResponse(
    string CampaignId,
    string InteractionType,
    long Count,
    long UniqueCustomers,
    string Window,
    DateTimeOffset? From,
    DateTimeOffset? To,
    bool Finalized,
    string Source,
    DateTimeOffset GeneratedAt);
