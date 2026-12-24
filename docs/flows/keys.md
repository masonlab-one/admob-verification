# Google's keys

_Step 4 of 6 in the [reading order](../README.md#reading-order)._

Google publishes its verifier keys at `https://gstatic.com/admob/reward/verifier-keys.json` and rotates them now and
then. `HttpAdMobKeySource` handles them:

- **Cache.** Keys are kept for `KeyCacheDuration` (6 hours by default). Google asks for at most 24 hours, so a longer
  setting is refused at startup.
- **Unknown key id.** A callback signed with a new key triggers a fetch, at most once per `MinRefreshInterval`
  (1 minute), so a flood of forged key ids can't turn into a flood of requests to Google.
- **Outages.** If a fetch fails, keys under a day old keep working. With no usable keys the verdict is
  `KeysUnavailable`.
- **One per app.** The source is registered as a singleton, so every request shares the cache.

## Settings

```csharp
builder.Services.AddAdMobVerification(options =>
{
    options.KeyCacheDuration = TimeSpan.FromHours(12);
    options.MinRefreshInterval = TimeSpan.FromMinutes(5);
});
```

The keys are fetched with the named `HttpClient` `AdMobVerificationServiceCollectionExtensions.HttpClientName`, with a
10-second timeout, created fresh for each fetch so it follows DNS changes. A request that a resilience handler refuses
or times out counts as a failed fetch, like an outage. Configure the client to add a proxy or a resilience handler:

```csharp
builder.Services.AddHttpClient(AdMobVerificationServiceCollectionExtensions.HttpClientName)
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { Proxy = new WebProxy("http://proxy:8080") });
```

## Your own key source

Register an `IAdMobKeySource` before `AddAdMobVerification` to replace the HTTP source.

To share keys between servers, cache what `AdMobKeyFetcher` returns. It downloads and reads Google's file, with no cache
of its own, and `AddAdMobVerification` registers it. For example, with `HybridCache` (from
`Microsoft.Extensions.Caching.Hybrid`):

```csharp
public sealed class SharedKeys(AdMobKeyFetcher fetcher, HybridCache cache) : IAdMobKeySource
{
    private static readonly HybridCacheEntryOptions Entry = new() { Expiration = TimeSpan.FromHours(6) };

    public async Task<IReadOnlyDictionary<long, byte[]>?> GetKeysAsync(bool refresh, CancellationToken cancellationToken = default)
    {
        if (refresh)
        {
            await cache.RemoveAsync("admob-keys", cancellationToken);
        }

        return await cache.GetOrCreateAsync("admob-keys", fetcher.FetchAsync, Entry, cancellationToken: cancellationToken);
    }
}

builder.Services.AddHybridCache();
builder.Services.AddSingleton<IAdMobKeySource, SharedKeys>();
builder.Services.AddAdMobVerification();
```

Keep the expiry under Google's 24-hour limit. A refresh is asked for when a callback names an unknown key id, so limit
how often your source acts on it, as `HttpAdMobKeySource` does with `MinRefreshInterval`.

In tests, return fixed keys:

```csharp
public sealed class TestKeys(long keyId, byte[] publicKey) : IAdMobKeySource
{
    public Task<IReadOnlyDictionary<long, byte[]>?> GetKeysAsync(bool refresh, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyDictionary<long, byte[]>?>(new Dictionary<long, byte[]> { [keyId] = publicKey });
}
```

Keys are DER-encoded SubjectPublicKeyInfo bytes (the `base64` field of Google's file, decoded).

---

<!-- nav -->
- Previous: [Grant the reward once](grant-once.md)
- [Documentation home](../README.md)
- Next: [API reference](../reference.md)
