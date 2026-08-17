using Ads.Analytics.Api.Contracts;
using Ads.Analytics.Api.Domain;
using Ads.Analytics.Api.Storage;
using Microsoft.Extensions.Options;

namespace Ads.Analytics.Api.Insights;

public sealed class InsightsService : IInsightsService
{
    private readonly ILiveCounterStore liveCounters;
    private readonly IAggregateStore aggregates;
    private readonly InsightsOptions options;
    private readonly TimeProvider clock;
    private readonly ILogger<InsightsService> logger;

    public InsightsService(
        ILiveCounterStore liveCounters,
        IAggregateStore aggregates,
        IOptions<InsightsOptions> options,
        TimeProvider clock,
        ILogger<InsightsService> logger)
    {
        this.liveCounters = liveCounters;
        this.aggregates = aggregates;
        this.options = options.Value;
        this.clock = clock;
        this.logger = logger;
    }

    public async Task<InsightResponse> GetAsync(
        string tenantId,
        string campaignId,
        InteractionType type,
        InsightQuery query,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();

        return query.IsLive
            ? await GetLiveAsync(tenantId, campaignId, type, now, cancellationToken)
            : await GetRangeAsync(tenantId, campaignId, type, query, now, cancellationToken);
    }

    private async Task<InsightResponse> GetLiveAsync(
        string tenantId,
        string campaignId,
        InteractionType type,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var cached = await liveCounters.GetAsync(tenantId, campaignId, type, cancellationToken);
        if (cached is not null)
        {
            return Build(campaignId, type, cached.Count, cached.UniqueCustomers, "live", null, null, false, "cache", now);
        }

        var dayStart = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var rebuilt = await aggregates.QueryAsync(
            new AggregateQuery(tenantId, campaignId, type, dayStart, now),
            cancellationToken);

        await liveCounters.SetAsync(
            tenantId,
            campaignId,
            type,
            new LiveCounter(rebuilt.Count, rebuilt.UniqueCustomers),
            cancellationToken);

        logger.LogInformation(
            "Live counter miss for campaign {CampaignId} and type {InteractionType}, rebuilt from the aggregate store",
            campaignId,
            InteractionTypes.ToWireValue(type));

        return Build(campaignId, type, rebuilt.Count, rebuilt.UniqueCustomers, "live", null, null, false, "store", now);
    }

    private async Task<InsightResponse> GetRangeAsync(
        string tenantId,
        string campaignId,
        InteractionType type,
        InsightQuery query,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var to = query.To ?? now;
        var from = query.From ?? to.AddHours(-options.DefaultRangeHours);

        var result = await aggregates.QueryAsync(
            new AggregateQuery(tenantId, campaignId, type, from, to),
            cancellationToken);

        return Build(campaignId, type, result.Count, result.UniqueCustomers, "range", from, to, result.Finalized, "store", now);
    }

    private static InsightResponse Build(
        string campaignId,
        InteractionType type,
        long count,
        long uniqueCustomers,
        string window,
        DateTimeOffset? from,
        DateTimeOffset? to,
        bool finalized,
        string source,
        DateTimeOffset generatedAt)
    {
        return new InsightResponse(
            campaignId,
            InteractionTypes.ToWireValue(type),
            count,
            uniqueCustomers,
            window,
            from,
            to,
            finalized,
            source,
            generatedAt);
    }
}
