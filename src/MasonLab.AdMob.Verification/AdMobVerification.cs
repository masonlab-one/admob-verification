namespace MasonLab.AdMob.Verification;

/// <summary>The verdict on a callback, and the callback itself when it is <see cref="AdMobVerdict.Verified"/>.</summary>
/// <param name="Verdict">Whether the callback can be trusted.</param>
/// <param name="Callback">The parsed callback; set only when verified.</param>
public sealed record AdMobVerification(AdMobVerdict Verdict, AdMobCallback? Callback)
{
    /// <summary>True when Google signed the callback.</summary>
    public bool IsVerified => Verdict == AdMobVerdict.Verified && Callback is not null;
}
