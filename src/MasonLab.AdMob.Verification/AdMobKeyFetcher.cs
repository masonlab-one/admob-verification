using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MasonLab.AdMob.Verification;

/// <summary>
/// Downloads and reads Google's verifier keys, with no cache of its own. <see cref="HttpAdMobKeySource"/> caches what it
/// returns; use it directly in your own <see cref="IAdMobKeySource"/> to keep the keys elsewhere, such as in a cache
/// shared between servers.
/// </summary>
public sealed class AdMobKeyFetcher
{
    private readonly Func<HttpClient> client;
    private readonly Uri keysUrl;

    /// <summary>Fetches with a new client from <paramref name="clients"/> each time, named <see cref="AdMobVerificationServiceCollectionExtensions.HttpClientName"/>.</summary>
    public AdMobKeyFetcher(IHttpClientFactory clients, IOptions<AdMobVerificationOptions> options)
    {
        ArgumentNullException.ThrowIfNull(clients);
        ArgumentNullException.ThrowIfNull(options);
        client = () => clients.CreateClient(AdMobVerificationServiceCollectionExtensions.HttpClientName);
        keysUrl = options.Value.KeysUrl;
    }

    /// <summary>Fetches with <paramref name="http"/>, which the caller keeps and disposes.</summary>
    public AdMobKeyFetcher(HttpClient http, IOptions<AdMobVerificationOptions> options)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        client = () => http;
        keysUrl = options.Value.KeysUrl;
    }

    /// <summary>
    /// Google's keys by key id, as DER-encoded SubjectPublicKeyInfo bytes; null when the download or its content failed,
    /// including a request a resilience handler refused or timed out. Only <paramref name="cancellationToken"/> throws.
    /// </summary>
    public async Task<IReadOnlyDictionary<long, byte[]>?> FetchAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await client().GetAsync(keysUrl, cancellationToken).ConfigureAwait(false);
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
            || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
            || IsResilienceRejection(exception))
        {
            return null;
        }
    }

    // Polly's timeout, open-circuit and rate-limiter refusals all derive from ExecutionRejectedException; matched by
    // name so the package doesn't depend on Polly.
    private static bool IsResilienceRejection(Exception exception)
    {
        for (var type = exception.GetType(); type is not null; type = type.BaseType)
        {
            if (type.FullName == "Polly.ExecutionRejectedException")
            {
                return true;
            }
        }

        return false;
    }
}
