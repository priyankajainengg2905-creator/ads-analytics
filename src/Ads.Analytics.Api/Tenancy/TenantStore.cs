using Microsoft.Extensions.Options;

namespace Ads.Analytics.Api.Tenancy;

public sealed class TenantStoreOptions
{
    public const string SectionName = "Tenancy";

    public List<TenantConfig> Tenants { get; set; } = new();
}

public interface ITenantStore
{
    TenantConfig? Find(string tenantId);
}

public sealed class ConfiguredTenantStore : ITenantStore
{
    private readonly IReadOnlyDictionary<string, TenantConfig> tenants;

    public ConfiguredTenantStore(IOptions<TenantStoreOptions> options)
    {
        tenants = options.Value.Tenants.ToDictionary(
            tenant => tenant.TenantId,
            tenant => tenant,
            StringComparer.OrdinalIgnoreCase);
    }

    public TenantConfig? Find(string tenantId)
    {
        tenants.TryGetValue(tenantId, out var config);
        return config;
    }
}
