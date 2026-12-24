# API reference

_Step 5 of 6 in the [reading order](README.md#reading-order)._

## Registration

`services.AddAdMobVerification(Action<AdMobVerificationOptions>? configure = null)` registers `AdMobVerifier`, checks the
options at startup, adds the named `HttpClient` `HttpClientName` (10-second timeout), and adds these unless already
registered:

- `AdMobKeyFetcher`: one shared fetcher that asks `IHttpClientFactory` for the named client on each fetch.
- `IAdMobKeySource`: one shared `HttpAdMobKeySource` that caches what the fetcher returns.
- `TimeProvider`: `TimeProvider.System`.

## `AdMobVerificationOptions`

| Setting | Default | Rule |
| --- | --- | --- |
| `KeysUrl` | `https://gstatic.com/admob/reward/verifier-keys.json` | Absolute https URL. |
| `KeyCacheDuration` | 6 hours | More than zero, at most 24 hours. |
| `MinRefreshInterval` | 1 minute | Not negative. |

## `AdMobVerifier`

| Member | Behaviour |
| --- | --- |
| `VerifyAsync(query)` | Takes the raw query string, with or without `?`. Returns an `AdMobVerification`. Never throws for bad input. |
| `MaxQueryLength` | 4,096. Longer queries are `Invalid` without any work. |

## `AdMobVerification`

`Verdict` (`AdMobVerdict`), `Callback` (set only when verified) and `IsVerified`.

## `AdMobVerdict`

`Verified`, `NotSigned`, `Invalid`, `KeysUnavailable`. See [Verify a callback](flows/verify-callback.md).

## `AdMobCallback`

| Property | From | Type |
| --- | --- | --- |
| `AdNetwork` | `ad_network` | string |
| `AdUnit` | `ad_unit` | string |
| `RewardItem` | `reward_item` | string |
| `RewardAmount` | `reward_amount` | int |
| `Timestamp` | `timestamp` (milliseconds) | DateTimeOffset, UTC |
| `TransactionId` | `transaction_id` | string |
| `UserId` | `user_id` | string or null |
| `CustomData` | `custom_data` | string or null, decoded |
| `KeyId` | `key_id` | long |

## `IAdMobKeySource` and `HttpAdMobKeySource`

`GetKeysAsync(refresh)` returns DER SubjectPublicKeyInfo bytes by key id, or null when none are usable.
`HttpAdMobKeySource` caches, throttles refreshes and keeps keys under a day old through a failed fetch. It is
thread-safe and disposable.

## `AdMobKeyFetcher`

`FetchAsync()` downloads and reads Google's key file each time it is called, with no cache. It returns null when the
request fails, times out, is refused by a resilience handler, or returns content it can't read. Only the caller's own
cancellation throws. Construct it with `IHttpClientFactory` (a new named client per fetch) or with an `HttpClient` you own.

---

<!-- nav -->
- Previous: [Google's keys](flows/keys.md)
- [Documentation home](README.md)
- Next: [Troubleshooting and FAQ](troubleshooting.md)
