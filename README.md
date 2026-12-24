<p align="center"><img src="https://raw.githubusercontent.com/masonlab-one/admob-verification/main/assets/logo.png" alt="MasonLab" width="96"></p>

# MasonLab.AdMob.Verification

[![CI](https://github.com/masonlab-one/admob-verification/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/masonlab-one/admob-verification/actions/workflows/ci.yml)
[![NuGet](https://img.shields.io/nuget/vpre/MasonLab.AdMob.Verification?label=NuGet)](https://www.nuget.org/packages/MasonLab.AdMob.Verification)
[![NuGet downloads](https://img.shields.io/nuget/dt/MasonLab.AdMob.Verification?label=downloads)](https://www.nuget.org/packages/MasonLab.AdMob.Verification)
[![.NET](https://img.shields.io/badge/.NET-10.0%20%7C%2011.0-512BD4)](https://dotnet.microsoft.com/)
[![License: MIT OR Apache-2.0](https://img.shields.io/badge/license-MIT%20OR%20Apache--2.0-blue)](https://github.com/masonlab-one/admob-verification#licence)
[![Docs](https://img.shields.io/badge/docs-docs.masonlab.one-2563EB)](https://docs.masonlab.one/packages/admob-verification/)

Check that an AdMob rewarded-ad callback really came from Google before you grant the reward.

When a user finishes a rewarded ad, AdMob calls your server with the reward. Anyone who finds that URL can call it too,
so Google signs each callback, and your server must check the signature against Google's published keys. Google ships
a verifier for Java only.

`MasonLab.AdMob.Verification` does the check for .NET: it fetches and caches Google's keys, verifies the ECDSA
signature over the query exactly as received, and returns the parsed callback.

```csharp
builder.Services.AddAdMobVerification();

app.MapGet("/admob/reward", async (HttpContext context, AdMobVerifier verifier, CancellationToken cancellationToken) =>
{
    var result = await verifier.VerifyAsync(context.Request.QueryString.Value, cancellationToken);
    if (result.Verdict == AdMobVerdict.KeysUnavailable)
    {
        return Results.StatusCode(503);   // AdMob retries
    }

    if (!result.IsVerified)
    {
        return Results.Ok();              // not from Google: grant nothing
    }

    // Grant once per result.Callback.TransactionId: AdMob may send the same callback again.
    return Results.Ok();
});
```

Targets .NET 10 and 11. Depends only on Microsoft.Extensions.Http. Trim- and AOT-safe.

## Install

```sh
dotnet add package MasonLab.AdMob.Verification
```

## What it checks

- **The signature.** ECDSA P-256 with SHA-256 over everything before `&signature=`, byte for byte.
- **The key.** Looked up by `key_id` in Google's published keys. An unknown id fetches the keys again (at most once a
  minute, so forged ids can't flood Google), then fails.
- **The fields.** A signed callback missing a required field, or with an unreadable amount or timestamp, is refused.
- **The size.** A query over 4,096 characters is refused unread.

| Verdict | Meaning | Answer AdMob with |
| --- | --- | --- |
| `Verified` | Google signed it. `Callback` holds the reward, user id and custom data. | 200 |
| `NotSigned` | No signature: not from Google, or SSV isn't set up for the ad unit. | 200 (nothing to retry) |
| `Invalid` | Wrong signature, unknown key, or malformed. | 200 (nothing to retry) |
| `KeysUnavailable` | Google's keys couldn't be fetched, so nothing is known. | 5xx, so AdMob retries |

Keys are cached for 6 hours (Google allows up to 24) and kept through a failed refresh while they are under a day old.

## Documentation

The full guide is on [docs.masonlab.one](https://docs.masonlab.one/packages/admob-verification/). Start with
[Getting started](https://github.com/masonlab-one/admob-verification/blob/main/docs/getting-started.md).

## Licence

Licensed under either of [MIT](https://github.com/masonlab-one/admob-verification/blob/main/LICENSE-MIT) or
[Apache-2.0](https://github.com/masonlab-one/admob-verification/blob/main/LICENSE-APACHE), at your option.

AdMob is a trademark of Google LLC. This package is not made or endorsed by Google.

## Contributing

See [CONTRIBUTING.md](https://github.com/masonlab-one/admob-verification/blob/main/CONTRIBUTING.md). Security
issues: [SECURITY.md](https://github.com/masonlab-one/admob-verification/blob/main/SECURITY.md).
