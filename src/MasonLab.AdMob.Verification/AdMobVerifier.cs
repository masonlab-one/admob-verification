using System.Buffers.Text;
using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace MasonLab.AdMob.Verification;

/// <summary>
/// Checks AdMob rewarded-ad callbacks (server-side verification). Pass the raw query string exactly as received:
/// the signature covers its bytes, so a decoded or re-ordered query never verifies.
/// </summary>
public sealed class AdMobVerifier(IAdMobKeySource keys)
{
    /// <summary>The longest query accepted. Real callbacks are far shorter; anything longer is refused unread.</summary>
    public const int MaxQueryLength = 4096;

    private const string SignatureMarker = "&signature=";

    /// <summary>
    /// The verdict on the callback whose query string is <paramref name="query"/> (with or without the leading
    /// <c>?</c>), with the parsed callback when it is verified.
    /// </summary>
    public async Task<AdMobVerification> VerifyAsync(string? query, CancellationToken cancellationToken = default)
    {
        query = (query ?? string.Empty).TrimStart('?');
        if (query.Length > MaxQueryLength)
        {
            return new(AdMobVerdict.Invalid, null);
        }

        var at = query.LastIndexOf(SignatureMarker, StringComparison.Ordinal);
        if (at < 0)
        {
            return new(AdMobVerdict.NotSigned, null);
        }

        var signed = query[..at];
        var tail = Parameters(query[(at + 1)..]);
        if (!tail.TryGetValue("signature", out var signatureText) || !tail.TryGetValue("key_id", out var keyIdText)
            || string.IsNullOrEmpty(signatureText) || string.IsNullOrEmpty(keyIdText))
        {
            return new(AdMobVerdict.NotSigned, null);
        }

        if (!long.TryParse(keyIdText, NumberStyles.None, CultureInfo.InvariantCulture, out var keyId) || !TryDecode(signatureText, out var signature))
        {
            return new(AdMobVerdict.Invalid, null);
        }

        var known = await keys.GetKeysAsync(refresh: false, cancellationToken).ConfigureAwait(false);
        if (known is null || !known.ContainsKey(keyId))
        {
            known = await keys.GetKeysAsync(refresh: true, cancellationToken).ConfigureAwait(false);
        }

        if (known is null)
        {
            return new(AdMobVerdict.KeysUnavailable, null);
        }

        if (!known.TryGetValue(keyId, out var key) || !SignatureMatches(key, signed, signature))
        {
            return new(AdMobVerdict.Invalid, null);
        }

        var callback = Parse(Parameters(signed), keyId);
        return callback is null ? new(AdMobVerdict.Invalid, null) : new(AdMobVerdict.Verified, callback);
    }

    private static bool SignatureMatches(byte[] key, string signed, byte[] signature)
    {
        try
        {
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportSubjectPublicKeyInfo(key, out _);
            return ecdsa.VerifyData(Encoding.UTF8.GetBytes(signed), signature, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        }
        catch (CryptographicException)
        {
            return false;
        }
    }

    private static bool TryDecode(string text, out byte[] bytes)
    {
        bytes = [];
        var unescaped = WebUtility.UrlDecode(text).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        if (!Base64Url.IsValid(unescaped))
        {
            return false;
        }

        bytes = Base64Url.DecodeFromChars(unescaped);
        return bytes.Length > 0;
    }

    private static AdMobCallback? Parse(Dictionary<string, string> values, long keyId)
    {
        string? Get(string name) => values.TryGetValue(name, out var value) && value.Length > 0 ? value : null;

        var network = Get("ad_network");
        var unit = Get("ad_unit");
        var item = Get("reward_item");
        var transaction = Get("transaction_id");
        if (network is null || unit is null || item is null || transaction is null
            || !int.TryParse(Get("reward_amount"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var amount)
            || !long.TryParse(Get("timestamp"), NumberStyles.None, CultureInfo.InvariantCulture, out var milliseconds))
        {
            return null;
        }

        DateTimeOffset timestamp;
        try
        {
            timestamp = DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
        }
        catch (ArgumentOutOfRangeException)
        {
            return null;
        }

        return new AdMobCallback(network, unit, item, amount, timestamp, transaction, Get("user_id"), Get("custom_data"), keyId);
    }

    private static Dictionary<string, string> Parameters(string query)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var equals = pair.IndexOf('=', StringComparison.Ordinal);
            var name = WebUtility.UrlDecode(equals < 0 ? pair : pair[..equals]);
            values.TryAdd(name, equals < 0 ? string.Empty : WebUtility.UrlDecode(pair[(equals + 1)..]));
        }

        return values;
    }
}
