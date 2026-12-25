using Microsoft.Extensions.Options;

namespace MasonLab.AdMob.Verification;

/// <summary>
/// Fetches Google's verifier keys with an <see cref="AdMobKeyFetcher"/> and keeps them in memory for <see cref="AdMobVerificationOptions.KeyCacheDuration"/>.
/// A refresh asked for within <see cref="AdMobVerificationOptions.MinRefreshInterval"/> of the last fetch returns the
/// kept keys. Thread-safe; register it once.
/// </summary>
public sealed class HttpAdMobKeySource(AdMobKeyFetcher fetcher, IOptions<AdMobVerificationOptions> options, TimeProvider timeProvider) : IAdMobKeySource, IDisposable
{
    private readonly AdMobVerificationOptions settings = options.Value;
    private readonly SemaphoreSlim gate = new(1, 1);
    private IReadOnlyDictionary<long, byte[]>? keys;
    private DateTimeOffset fetchedAt = DateTimeOffset.MinValue;
    private DateTimeOffset triedAt = DateTimeOffset.MinValue;

    /// <summary>Fetches with <paramref name="http"/>, which the caller keeps and disposes.</summary>
    public HttpAdMobKeySource(HttpClient http, IOptions<AdMobVerificationOptions> options, TimeProvider timeProvider)
        : this(new AdMobKeyFetcher(http, options), options, timeProvider)
    {
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<long, byte[]>?> GetKeysAsync(bool refresh, CancellationToken cancellationToken = default)
    {
        await gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var now = timeProvider.GetUtcNow();
            var fresh = keys is not null && now - fetchedAt < settings.KeyCacheDuration;
            var mayFetch = now - triedAt >= settings.MinRefreshInterval;
            if ((fresh && !refresh) || (!mayFetch && keys is not null))
            {
                return keys;
            }

            if (!mayFetch)
            {
                return null;
            }

            triedAt = now;
            var fetched = await fetcher.FetchAsync(cancellationToken).ConfigureAwait(false);
            if (fetched is not null)
            {
                keys = fetched;
                fetchedAt = now;
            }

            // A failed fetch keeps keys that are still within Google's 24-hour limit.
            return keys is not null && now - fetchedAt < TimeSpan.FromHours(24) ? keys : null;
        }
        finally
        {
            gate.Release();
        }
    }

    /// <inheritdoc />
    public void Dispose() => gate.Dispose();
}
