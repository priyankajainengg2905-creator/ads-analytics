namespace Ads.Analytics.Api.Contracts;

public sealed class InsightQuery
{
    public DateTimeOffset? From { get; set; }

    public DateTimeOffset? To { get; set; }

    public bool IsLive => From is null && To is null;

    public void ApplyDefaultRange(int hours, DateTimeOffset now)
    {
        if (!IsLive)
        {
            return;
        }

        To = now;
        From = now.AddHours(-hours);
    }

    public bool TryValidate(int retentionDays, DateTimeOffset now, out string? error)
    {
        error = null;

        if (From is null && To is not null)
        {
            error = "'from' is required when 'to' is supplied.";
        }
        else if (From is not null && To is not null && To <= From)
        {
            error = "'to' must be later than 'from'.";
        }
        else if (From is not null && From < now.AddDays(-retentionDays))
        {
            error = $"'from' is outside the retention window of {retentionDays} days.";
        }

        return error is null;
    }
}
