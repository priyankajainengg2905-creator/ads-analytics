namespace Ads.Analytics.Api.Insights;

public sealed class InsightsOptions
{
    public const string SectionName = "Insights";

    public int LiveCacheTtlSeconds { get; set; } = 172800;

    public int DefaultRangeHours { get; set; } = 24;

    public bool SeedSampleData { get; set; }
}
