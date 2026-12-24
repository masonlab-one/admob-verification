# MasonLab.AdMob.Verification documentation

How the package checks AdMob rewarded-ad callbacks. The project
[README](https://github.com/masonlab-one/admob-verification#readme) has the short pitch.

## Reading order

New to the package? Read [Getting started](getting-started.md) first. Every page ends with links to the previous and
next page in this order.

| Step | Page | What it covers |
| --- | --- | --- |
| 1 | [Getting started](getting-started.md) | Install, register, the callback endpoint, and turning SSV on in AdMob. |
| 2 | [Verify a callback](flows/verify-callback.md) | What is checked, each verdict, and what to answer AdMob. |
| 3 | [Grant the reward once](flows/grant-once.md) | Retries, duplicate callbacks and the user id. |
| 4 | [Google's keys](flows/keys.md) | Fetching, caching, refreshing, and replacing the key source. |
| 5 | [API reference](reference.md) | Every public type and setting. |
| 6 | [Troubleshooting and FAQ](troubleshooting.md) | Callbacks that don't verify, and common questions. |

## Terms

- **SSV (server-side verification):** AdMob calling your server when a user earns a reward, with a signed query.
- **Key id:** the id of the Google key that signed a callback, sent as `key_id`.
