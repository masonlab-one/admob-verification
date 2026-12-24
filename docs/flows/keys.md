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
10-second timeout. Configure it to add a proxy or a resilience handler:

```csharp
builder.Services.AddHttpClient(AdMobVerificationServiceCollectionExtensions.HttpClientName)
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { Proxy = new WebProxy("http://proxy:8080") });
```

## Your own key source

Register an `IAdMobKeySource` before `AddAdMobVerification` to replace the HTTP source, for example to share keys
between servers through a distributed cache, or in tests:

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
