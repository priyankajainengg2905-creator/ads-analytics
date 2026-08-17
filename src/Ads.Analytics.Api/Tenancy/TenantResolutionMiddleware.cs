using Microsoft.AspNetCore.Mvc;

namespace Ads.Analytics.Api.Tenancy;

public sealed class TenantResolutionMiddleware
{
    public const string TenantHeader = "X-Tenant-Id";

    private static readonly string[] BypassPrefixes = { "/health", "/swagger" };

    private readonly RequestDelegate next;
    private readonly ILogger<TenantResolutionMiddleware> logger;

    public TenantResolutionMiddleware(RequestDelegate next, ILogger<TenantResolutionMiddleware> logger)
    {
        this.next = next;
        this.logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ITenantStore store, TenantContext tenantContext)
    {
        if (BypassPrefixes.Any(prefix => context.Request.Path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase)))
        {
            await next(context);
            return;
        }

        var tenantId = context.User.FindFirst("tenant_id")?.Value
            ?? context.Request.Headers[TenantHeader].ToString();

        if (string.IsNullOrWhiteSpace(tenantId))
        {
            await WriteProblemAsync(
                context,
                StatusCodes.Status400BadRequest,
                "Tenant is missing",
                $"Supply the tenant through the {TenantHeader} header or a tenant_id claim.");
            return;
        }

        var config = store.Find(tenantId.Trim());
        if (config is null || !config.Enabled)
        {
            logger.LogWarning("Rejected request for unknown or disabled tenant {TenantId}", tenantId);
            await WriteProblemAsync(
                context,
                StatusCodes.Status403Forbidden,
                "Tenant is not allowed",
                "The tenant is unknown or currently disabled on this platform.");
            return;
        }

        tenantContext.Set(config);

        using (logger.BeginScope(new Dictionary<string, object> { ["TenantId"] = config.TenantId }))
        {
            await next(context);
        }
    }

    private static Task WriteProblemAsync(HttpContext context, int statusCode, string title, string detail)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        return context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        });
    }
}
