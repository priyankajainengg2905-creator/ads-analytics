using Ads.Analytics.Api.Domain;
using Ads.Analytics.Api.Insights;
using Ads.Analytics.Api.Tenancy;
using Microsoft.Extensions.Options;

namespace Ads.Analytics.Api.Storage;

public sealed class SampleDataLoader : IHostedService
{
    private static readonly string[] Campaigns = { "cmp8812", "cmp9001" };

    private readonly InMemoryAggregateStore store;
    private readonly TenantStoreOptions tenants;
    private readonly InsightsOptions options;
    private readonly TimeProvider clock;

    public SampleDataLoader(
        InMemoryAggregateStore store,
        IOptions<TenantStoreOptions> tenants,
        IOptions<InsightsOptions> options,
        TimeProvider clock)
    {
        this.store = store;
        this.tenants = tenants.Value;
        this.options = options.Value;
        this.clock = clock;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!options.SeedSampleData)
        {
            return Task.CompletedTask;
        }

        var now = clock.GetUtcNow();
        var random = new Random(7);

        foreach (var tenant in tenants.Tenants)
        {
            foreach (var campaign in Campaigns)
            {
                for (var minutesAgo = 0; minutesAgo < 240; minutesAgo++)
                {
                    var occurredAt = now.AddMinutes(-minutesAgo);
                    var finalized = minutesAgo > 60;

                    for (var i = 0; i < random.Next(1, 6); i++)
                    {
                        var customerId = $"user-{random.Next(1, 400)}";
                        store.Record(tenant.TenantId, campaign, InteractionType.Impression, occurredAt, customerId, finalized);

                        if (random.Next(0, 4) == 0)
                        {
                            store.Record(tenant.TenantId, campaign, InteractionType.Click, occurredAt, customerId, finalized);
                        }
                    }
                }
            }
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
