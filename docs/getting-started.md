# Getting started

_Step 1 of 6 in the [reading order](README.md#reading-order)._

## 1. Install

```sh
dotnet add package MasonLab.AdMob.Verification
```

## 2. Register

```csharp
builder.Services.AddAdMobVerification();
```

The defaults fit most apps. The settings are checked at startup.

## 3. Add the callback endpoint

```csharp
using MasonLab.AdMob.Verification;

app.MapGet("/admob/reward", async (HttpContext context, AdMobVerifier verifier, CancellationToken cancellationToken) =>
{
    var result = await verifier.VerifyAsync(context.Request.QueryString.Value, cancellationToken);
    return result.Verdict switch
    {
        AdMobVerdict.Verified => Results.Ok(),          // grant the reward here, once per transaction id
        AdMobVerdict.KeysUnavailable => Results.StatusCode(503),
        _ => Results.Ok(),
    };
});
```

Pass `QueryString.Value`, the raw query. Don't rebuild it from `Request.Query`: decoding or re-ordering changes the
signed bytes.

## 4. Turn SSV on in AdMob

In the AdMob console, open the rewarded ad unit, turn on server-side verification and enter your endpoint's URL. The
console's "Verify URL" button sends a signed test callback.

In the app, set the user id and custom data on the rewarded ad's server-side verification options, so the callback
says whom to reward.

## How a callback is checked

```mermaid
sequenceDiagram
    autonumber
    participant AdMob
    participant App as Your endpoint
    participant V as AdMobVerifier
    participant K as Key source (cached)
    participant G as gstatic.com

    AdMob->>App: GET /admob/reward?...&signature=...&key_id=...
    App->>V: VerifyAsync(raw query)
    V->>K: Keys
    alt Keys older than the cache time, or key id unknown
        K->>G: verifier-keys.json
        G-->>K: Keys by id
    end
    K-->>V: Keys by id
    V->>V: ECDSA P-256 check over the text before &signature=
    V-->>App: Verdict and callback
    App-->>AdMob: 200, or 503 when keys are unavailable
```

---

<!-- nav -->
- [Documentation home](README.md)
- Next: [Verify a callback](flows/verify-callback.md)
