namespace MasonLab.AdMob.Verification;

/// <summary>Google's AdMob verifier keys, by key id.</summary>
public interface IAdMobKeySource
{
    /// <summary>
    /// The keys, as DER-encoded SubjectPublicKeyInfo by key id, or null when they can't be fetched. With
    /// <paramref name="refresh"/>, fetch again (a callback named an unknown key id); a source may limit how often.
    /// </summary>
    Task<IReadOnlyDictionary<long, byte[]>?> GetKeysAsync(bool refresh, CancellationToken cancellationToken = default);
}
