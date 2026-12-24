using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace MasonLab.AdMob.Verification.Tests;

/// <summary>Plays Google: a P-256 key that signs callbacks the way AdMob does.</summary>
internal sealed class Signer : IDisposable
{
    public const string Body =
        "ad_network=5450213213286189855&ad_unit=1234567890&custom_data=order%3D42%26plan%3Dpro&reward_amount=10&reward_item=coins"
        + "&timestamp=1766570400000&transaction_id=123456789abcdef&user_id=user-1";

    private readonly ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    public Signer(long keyId) => KeyId = keyId;

    public long KeyId { get; }

    public byte[] PublicKey => key.ExportSubjectPublicKeyInfo();

    public string Base64PublicKey => Convert.ToBase64String(PublicKey);

    public string Sign(string body = Body) => Sign(body, KeyId);

    public string Sign(string body, long keyId)
    {
        var signature = key.SignData(Encoding.UTF8.GetBytes(body), HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
        return $"{body}&signature={Base64Url.EncodeToString(signature)}&key_id={keyId}";
    }

    public void Dispose() => key.Dispose();
}
