namespace Encryption.Domain.Interfaces;

/// <summary>Açık anahtarlı yöntemlerin akış verisi.</summary>
public interface IKeyPairFlowBuilder
{
    /// <summary>Anahtar üretildiğinde ekranda gösterilecek kısa bilgi.</summary>
    (string Label, string Fingerprint) Describe(IKeyPairCipher cipher, string publicPem);

    object Build(IKeyPairCipher cipher, string pem, byte[] envelope, byte[] plaintext, bool decrypt);
}
