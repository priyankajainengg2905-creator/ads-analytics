using System.Collections.Concurrent;
using Ads.Analytics.Api.Domain;

namespace Ads.Analytics.Api.Storage;

public sealed class InMemoryAggregateStore : IAggregateStore
{
    private sealed class MinuteBucket
    {
        public long Count;

        public HashSet<string> Customers { get; } = new(StringComparer.Ordinal);

        public bool Finalized { get; set; }
    }

    private readonly ConcurrentDictionary<string, ConcurrentDictionary<DateTimeOffset, MinuteBucket>> partitions =
        new(StringComparer.Ordinal);

    public void Record(
        string tenantId,
        string campaignId,
        InteractionType type,
        DateTimeOffset occurredAt,
        string customerId,
        bool finalized)
    {
        var minute = FloorTo(occurredAt, TimeSpan.FromMinutes(1));
        var buckets = partitions.GetOrAdd(
            PartitionKey(tenantId, campaignId, type, minute),
            _ => new ConcurrentDictionary<DateTimeOffset, MinuteBucket>());

        var bucket = buckets.GetOrAdd(minute, _ => new MinuteBucket());

        lock (bucket)
        {
            bucket.Count++;
            bucket.Customers.Add(customerId);
            bucket.Finalized = finalized;
        }
    }

    public Task<AggregateResult> QueryAsync(AggregateQuery query, CancellationToken cancellationToken)
    {
        var customers = new HashSet<string>(StringComparer.Ordinal);
        long count = 0;
        var finalized = true;
        var matched = false;

        foreach (var day in EnumerateDays(query.From, query.To))
        {
            if (!partitions.TryGetValue(PartitionKey(query.TenantId, query.CampaignId, query.Type, day), out var buckets))
            {
                continue;
            }

            foreach (var (minute, bucket) in buckets)
            {
                if (minute < query.From || minute > query.To)
                {
                    continue;
                }

                lock (bucket)
                {
                    count += bucket.Count;
                    customers.UnionWith(bucket.Customers);
                    finalized &= bucket.Finalized;
                }

                matched = true;
            }
        }

        return Task.FromResult(new AggregateResult(count, customers.Count, matched && finalized));
    }

    private static IEnumerable<DateTimeOffset> EnumerateDays(DateTimeOffset from, DateTimeOffset to)
    {
        for (var day = FloorTo(from, TimeSpan.FromDays(1)); day <= to; day = day.AddDays(1))
        {
            yield return day;
        }
    }

    private static string PartitionKey(string tenantId, string campaignId, InteractionType type, DateTimeOffset within)
    {
        var day = FloorTo(within, TimeSpan.FromDays(1));
        return $"{tenantId}|{campaignId}|{InteractionTypes.ToWireValue(type)}|{day:yyyy-MM-dd}";
    }

    private static DateTimeOffset FloorTo(DateTimeOffset value, TimeSpan size)
    {
        return new DateTimeOffset(value.UtcTicks - (value.UtcTicks % size.Ticks), TimeSpan.Zero);
    }
}
