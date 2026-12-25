# Troubleshooting and FAQ

_Step 6 of 6 in the [reading order](README.md#reading-order)._

## Every callback is `Invalid`

- **The query was rebuilt.** Pass `HttpContext.Request.QueryString.Value` (or the raw text after `?`). Rebuilding it
  from parsed values decodes and re-orders it, and the signature no longer matches.
- **A proxy rewrote the URL.** Some proxies and URL rewrite rules re-encode query strings. Check the query your app
  receives against the one AdMob sent.

## Every callback is `NotSigned`

SSV isn't on for the ad unit, or the request didn't come from AdMob. The console's "Verify URL" button sends a signed
test callback.

## `KeysUnavailable`

The server couldn't reach `gstatic.com`. Check outbound access from the server, or set a proxy on the named
`HttpClient` (see [Google's keys](flows/keys.md)). A resilience handler on that client that refuses or times out a
request gives the same verdict, so check its timeout and circuit-breaker settings too.

## The same reward arrives twice

That is normal: AdMob retries. Grant once per `TransactionId`; see [Grant the reward once](flows/grant-once.md).

## Does this check the ad was really watched?

It checks that Google sent the callback, which Google does only after the reward is earned. How much to trust ad
networks is up to Google; this package checks the signature.

---

<!-- nav -->
- Previous: [API reference](reference.md)
- [Documentation home](README.md)
