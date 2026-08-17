namespace Ads.Analytics.Api.Tenancy;

public sealed class TenantContext
{
    private TenantConfig? current;

    public void Set(TenantConfig config) => current = config;

    public TenantConfig Require()
    {
        return current ?? throw new InvalidOperationException("No tenant was resolved for the current request.");
    }
}
