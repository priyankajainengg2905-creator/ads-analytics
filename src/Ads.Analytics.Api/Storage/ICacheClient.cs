namespace Ads.Analytics.Api.Storage;

public interface ICacheClient
{
    Task<long?> GetAsync(string key, CancellationToken cancellationToken);

    Task SetAsync(string key, long value, TimeSpan expiry, CancellationToken cancellationToken);
}
