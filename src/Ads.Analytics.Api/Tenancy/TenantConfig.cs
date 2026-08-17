namespace Ads.Analytics.Api.Tenancy;

public sealed class TenantConfig
{
    public string TenantId { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public bool Enabled { get; set; }

    public int RetentionDays { get; set; } = 90;
}
