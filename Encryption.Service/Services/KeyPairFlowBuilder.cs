using System.Numerics;
using Encryption.Domain.Interfaces;
using Encryption.Domain.Models;

namespace Encryption.Service.Services;

/// <summary>Açık anahtarlı yöntemlerin (RSA, ML-KEM) akış verisi.</summary>
public sealed class KeyPairFlowBuilder : IKeyPairFlowBuilder
{
    private static object Part(string label, string kind, ReadOnlySpan<byte> b) => new { label, kind, hex = Convert.ToHexString(b) };

    /// <summary>Anahtar üretildiğinde ekranda gösterilecek kısa bilgi.</summary>
    public (string Label, string Fingerprint) Describe(IKeyPairCipher cipher, string publicPem)
    {
        if (cipher is MlKemHybridCipher)
        {
            using var kem = MlKemHybridCipher.ImportPublic(publicPem);
            return ($"{MlKemHybridCipher.Parameters.Name} · açık anahtar {MlKemHybridCipher.Parameters.EncapsulationKeySizeInBytes} bayt", MlKemHybridCipher.Fingerprint(kem));
        }
        using var rsa = RsaHybridCipher.ImportPublic(publicPem);
        return ($"RSA {rsa.KeySize} bit", RsaHybridCipher.Fingerprint(rsa));
    }

    public object Build(IKeyPairCipher cipher, string pem, byte[] env, byte[] plain, bool decrypt) =>
        cipher is MlKemHybridCipher ? BuildKem(cipher, pem, env, plain, decrypt) : BuildRsa(cipher, pem, env, plain, decrypt);

    private static object Aead(byte[] env, int aadExtraBytes, string extraName, int nonceBytes, int tagBytes) => new
    {
        engine = "AES",
        kind = "blok şifre (128 bit blok, 14 tur)",
        mac = "GCM",
        nonceBits = nonceBytes * 8,
        tagBits = tagBytes * 8,
        aadHex = Convert.ToHexString(env.AsSpan(0, CipherEnvelope.HeaderSize + (extraName == "kapsül" ? 0 : 2))),
        aadExtra = $"+ {extraName} ({aadExtraBytes} bayt)"
    };

    private static object BuildRsa(IKeyPairCipher cipher, string pem, byte[] env, byte[] plain, bool decrypt)
    {
        using var rsa = decrypt ? RsaHybridCipher.ImportPrivate(pem) : RsaHybridCipher.ImportPublic(pem);
        var p = RsaHybridCipher.Parse(env);
        int hdr = CipherEnvelope.HeaderSize;
        var parameters = rsa.ExportParameters(false);
        string fp = RsaHybridCipher.Fingerprint(rsa);

        return new
        {
            family = "keypair",
            algorithm = cipher.Algorithm.ToString(),
            name = cipher.DisplayName,
            key = new { label = $"RSA {rsa.KeySize} bit", fingerprint = fp },
            rsa = new
            {
                bits = rsa.KeySize,
                fingerprint = fp,
                exponent = new BigInteger(parameters.Exponent, isUnsigned: true, isBigEndian: true).ToString(),
                modulusHead = Convert.ToHexString(parameters.Modulus!.AsSpan(0, 12)),
                modulusDigits = new BigInteger(parameters.Modulus, isUnsigned: true, isBigEndian: true).ToString().Length,
                padding = "OAEP (SHA-256)",
                dataKeyBits = RsaHybridCipher.DataKeyBytes * 8,
                wrappedBytes = p.Wrapped.Length,
                maxDirectBytes = rsa.KeySize / 8 - 2 * 32 - 2,
                wrappedHex = Convert.ToHexString(p.Wrapped)
            },
            layout = new[]
            {
                Part("sürüm", "hdr", env.AsSpan(0, 1)), Part("yöntem", "hdr", env.AsSpan(1, 1)),
                Part("kilit boyu", "hdr", env.AsSpan(hdr, 2)), Part("kilitli veri anahtarı (RSA)", "wrap", p.Wrapped),
                Part("nonce", "nonce", p.Nonce), Part("şifreli metin", "body", p.Ciphertext), Part("mühür (GCM)", "tag", p.Tag)
            },
            aead = Aead(env, p.Wrapped.Length, "kilitli veri anahtarı", RsaHybridCipher.NonceSizeBytes, RsaHybridCipher.TagSizeBytes),
            bytes = plain.Length,
            envelopeBytes = env.Length
        };
    }

    private static object BuildKem(IKeyPairCipher cipher, string pem, byte[] env, byte[] plain, bool decrypt)
    {
        using var kem = decrypt ? MlKemHybridCipher.ImportPrivate(pem) : MlKemHybridCipher.ImportPublic(pem);
        var p = MlKemHybridCipher.Parse(env);
        var prm = MlKemHybridCipher.Parameters;
        string fp = MlKemHybridCipher.Fingerprint(kem);

        return new
        {
            family = "keypair",
            algorithm = cipher.Algorithm.ToString(),
            name = cipher.DisplayName,
            key = new { label = prm.Name, fingerprint = fp },
            kem = new
            {
                name = prm.Name,
                fingerprint = fp,
                publicKeyBytes = prm.EncapsulationKeySizeInBytes,
                privateKeyBytes = prm.DecapsulationKeySizeInBytes,
                capsuleBytes = p.Capsule.Length,
                secretBits = MlKemHybridCipher.SharedSecretBytes * 8,
                aesKeyBits = MlKemHybridCipher.AesKeyBytes * 8,
                capsuleHex = Convert.ToHexString(p.Capsule)
            },
            layout = new[]
            {
                Part("sürüm", "hdr", env.AsSpan(0, 1)), Part("yöntem", "hdr", env.AsSpan(1, 1)),
                Part("kapsül (ML-KEM)", "wrap", p.Capsule),
                Part("nonce", "nonce", p.Nonce), Part("şifreli metin", "body", p.Ciphertext), Part("mühür (GCM)", "tag", p.Tag)
            },
            aead = Aead(env, p.Capsule.Length, "kapsül", MlKemHybridCipher.NonceSizeBytes, MlKemHybridCipher.TagSizeBytes),
            bytes = plain.Length,
            envelopeBytes = env.Length
        };
    }
}
