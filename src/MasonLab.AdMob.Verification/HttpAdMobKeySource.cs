using System.Text.Json;
using Microsoft.Extensions.Options;

namespace MasonLab.AdMob.Verification;

/// <summary>
/// Fetches Google's verifier keys over HTTP and keeps them for <see cref="AdMobVerificationOptions.KeyCacheDuration"/>.
/// A refresh asked for within <see cref="AdMobVerificationOptions.MinRefreshInterval"/> of the last fetch returns the
/// kept keys. Thread-safe; register it once.
/// </summary>
public sealed class HttpAdMobKeySource(HttpClient http, IOptions<AdMobVerificationOptions> options, TimeProvider timeProvider) : IAdMobKeySource, IDisposable
{
    private readonly AdMobVerificationOptions settings = options.Value;
    private readonly SemaphoreSlim gate = new(1, 1);
    private IReadOnlyDictionary<long, byte[]>? keys;
    private DateTimeOffset fetchedAt = DateTimeOffset.MinValue;
    private DateTimeOffset triedAt = DateTimeOffset.MinValue;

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
            var fetched = await FetchAsync(cancellationToken).ConfigureAwait(false);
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

    private async Task<IReadOnlyDictionary<long, byte[]>?> FetchAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.GetAsync(settings.KeysUrl, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using (stream.ConfigureAwait(false))
            {
                using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken).ConfigureAwait(false);
                var result = new Dictionary<long, byte[]>();
                foreach (var key in json.RootElement.GetProperty("keys").EnumerateArray())
                {
                    result[key.GetProperty("keyId").GetInt64()] = Convert.FromBase64String(key.GetProperty("base64").GetString() ?? string.Empty);
                }

                return result.Count == 0 ? null : result;
            }
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or KeyNotFoundException or InvalidOperationException or FormatException
            or TaskCanceledException { InnerException: TimeoutException })
        {
            return null;
        }
    }
}
