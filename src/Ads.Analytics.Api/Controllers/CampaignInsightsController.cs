using Ads.Analytics.Api.Contracts;
using Ads.Analytics.Api.Domain;
using Ads.Analytics.Api.Insights;
using Ads.Analytics.Api.Tenancy;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Ads.Analytics.Api.Controllers;

[ApiController]
[Route("v1/ad/{campaignId}")]
[Produces("application/json")]
public sealed class CampaignInsightsController : ControllerBase
{
    private readonly IInsightsService insights;
    private readonly TenantContext tenant;
    private readonly InsightsOptions options;
    private readonly TimeProvider clock;

    public CampaignInsightsController(
        IInsightsService insights,
        TenantContext tenant,
        IOptions<InsightsOptions> options,
        TimeProvider clock)
    {
        this.insights = insights;
        this.tenant = tenant;
        this.options = options.Value;
        this.clock = clock;
    }

    [HttpGet("clicks")]
    [ProducesResponseType(typeof(InsightResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public Task<ActionResult<InsightResponse>> GetClicks(
        string campaignId,
        [FromQuery] InsightQuery query,
        CancellationToken cancellationToken)
    {
        return GetAsync(campaignId, InteractionType.Click, query, cancellationToken);
    }

    [HttpGet("impressions")]
    [ProducesResponseType(typeof(InsightResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public Task<ActionResult<InsightResponse>> GetImpressions(
        string campaignId,
        [FromQuery] InsightQuery query,
        CancellationToken cancellationToken)
    {
        return GetAsync(campaignId, InteractionType.Impression, query, cancellationToken);
    }

    [HttpGet("click_to_basket")]
    [ProducesResponseType(typeof(InsightResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public Task<ActionResult<InsightResponse>> GetClickToBasket(
        string campaignId,
        [FromQuery] InsightQuery query,
        CancellationToken cancellationToken)
    {
        return GetAsync(campaignId, InteractionType.ClickToBasket, query, cancellationToken);
    }

    [HttpGet("interactions")]
    [ProducesResponseType(typeof(InsightResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public Task<ActionResult<InsightResponse>> GetInteractions(
        string campaignId,
        [FromQuery] string? type,
        [FromQuery] InsightQuery query,
        CancellationToken cancellationToken)
    {
        if (!InteractionTypes.TryParse(type, out var interactionType))
        {
            return Task.FromResult<ActionResult<InsightResponse>>(Problem(
                title: "Invalid interaction type",
                detail: $"Supported values are {string.Join(", ", InteractionTypes.SupportedValues)}.",
                statusCode: StatusCodes.Status400BadRequest));
        }

        query.ApplyDefaultRange(options.DefaultRangeHours, clock.GetUtcNow());
        return GetAsync(campaignId, interactionType, query, cancellationToken);
    }

    private async Task<ActionResult<InsightResponse>> GetAsync(
        string campaignId,
        InteractionType type,
        InsightQuery query,
        CancellationToken cancellationToken)
    {
        var config = tenant.Require();

        if (!query.TryValidate(config.RetentionDays, clock.GetUtcNow(), out var error))
        {
            return Problem(title: "Invalid query", detail: error, statusCode: StatusCodes.Status400BadRequest);
        }

        var response = await insights.GetAsync(config.TenantId, campaignId, type, query, cancellationToken);
        return Ok(response);
    }
}
