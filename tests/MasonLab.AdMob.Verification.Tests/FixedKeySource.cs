namespace MasonLab.AdMob.Verification.Tests;

/// <summary>Returns set keys, or null to play an outage, and counts refreshes.</summary>
internal sealed class FixedKeySource(params Signer[] signers) : IAdMobKeySource
{
    public bool Unavailable { get; set; }

    public int Refreshes { get; private set; }

    public Task<IReadOnlyDictionary<long, byte[]>?> GetKeysAsync(bool refresh, CancellationToken cancellationToken = default)
    {
        if (refresh)
        {
            Refreshes++;
        }

        return Task.FromResult<IReadOnlyDictionary<long, byte[]>?>(
            Unavailable ? null : signers.ToDictionary(signer => signer.KeyId, signer => signer.PublicKey));
    }
}
