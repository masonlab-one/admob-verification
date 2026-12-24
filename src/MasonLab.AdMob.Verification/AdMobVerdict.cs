namespace MasonLab.AdMob.Verification;

/// <summary>Whether a callback can be trusted.</summary>
public enum AdMobVerdict
{
    /// <summary>Google signed it: grant the reward (once per transaction id).</summary>
    Verified,

    /// <summary>The query has no <c>signature</c> or <c>key_id</c>. Not from Google, or SSV is off for the ad unit.</summary>
    NotSigned,

    /// <summary>The signature doesn't match, the key id is unknown, or the query is malformed or too long.</summary>
    Invalid,

    /// <summary>Google's keys couldn't be fetched, so nothing is known. Answer with an error so AdMob retries.</summary>
    KeysUnavailable,
}
