namespace MasonLab.AdMob.Verification;

/// <summary>Where Google's keys come from and how long they are kept.</summary>
public sealed class AdMobVerificationOptions
{
    /// <summary>Google's published verifier keys.</summary>
    public Uri KeysUrl { get; set; } = new("https://gstatic.com/admob/reward/verifier-keys.json");

    /// <summary>How long fetched keys are kept. Six hours by default; Google asks for no more than 24.</summary>
    public TimeSpan KeyCacheDuration { get; set; } = TimeSpan.FromHours(6);

    /// <summary>The shortest gap between fetches caused by unknown key ids, so forged ids can't flood Google. One minute by default.</summary>
    public TimeSpan MinRefreshInterval { get; set; } = TimeSpan.FromMinutes(1);
}
