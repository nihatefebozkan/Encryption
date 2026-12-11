// ML-DSA ve SLH-DSA sınıfları .NET'te hâlâ "deneysel" (SYSLIB5006). Bilerek kapatıyoruz.
#pragma warning disable SYSLIB5006

using System.Security.Cryptography;
using Encryption.Core.Exceptions;
using Encryption.Domain.Enums;

namespace Encryption.Service.Services.Recipes;

/// <summary>
/// ③ İmza yuvası. Gönderen GİZLİ imza anahtarıyla imzalar; alıcı imzayı zarfın
/// içindeki açık anahtarla doğrular ve (verdiyse) beklediği gönderenin açık anahtarıyla
/// karşılaştırır.
///
/// Neden ikisi birden? İmzanın geçerli olması "bu anahtarın sahibi imzaladı" demektir;
/// "bu anahtar Nihat'ın" olduğunu ise alıcının bildiği açık anahtar kanıtlar.
/// </summary>
public interface IRecipeSigner
{
    RecipeSignature Id { get; }
    string Name { get; }
    bool Available { get; }
    int PublicKeyBytes { get; }
    int SignatureBytes { get; }

    (string PublicKeyPem, string PrivateKeyPem, byte[] RawPublicKey) Generate();
    /// <summary>Gizli anahtarla imzalar; doğrulama için ham açık anahtarı da döndürür.</summary>
    (byte[] Signature, byte[] RawPublicKey) Sign(string privateKeyPem, byte[] data);
    bool Verify(byte[] rawPublicKey, byte[] data, byte[] signature);
    /// <summary>PEM açık anahtarı ham biçime çevirir (beklenen gönderenle karşılaştırmak için).</summary>
    byte[] RawFromPublicPem(string publicKeyPem);
}

public static class RecipeSigners
{
    public static readonly IReadOnlyList<IRecipeSigner> All =
    [
        new MlDsaSigner(),
        new SlhDsaSigner(RecipeSignature.SlhDsa128s, SlhDsaAlgorithm.SlhDsaSha2_128s),
        new SlhDsaSigner(RecipeSignature.SlhDsa128f, SlhDsaAlgorithm.SlhDsaSha2_128f),
    ];

    public static IRecipeSigner? Get(RecipeSignature id) =>
        id == RecipeSignature.None ? null
        : All.FirstOrDefault(s => s.Id == id)
          ?? throw new EncryptionException(ErrorCodes.UnknownAlgorithm, $"Unknown signature: {id}.", 400);

    /// <summary>Ham açık anahtarın parmak izi: SHA-256'nın ilk 8 baytı.</summary>
    public static string Fingerprint(ReadOnlySpan<byte> rawPublicKey) =>
        string.Join(":", Convert.ToHexString(SHA256.HashData(rawPublicKey))[..16].Chunk(2).Select(c => new string(c)));

    private static void EnsurePrivate(string? pem)
    {
        if (string.IsNullOrWhiteSpace(pem))
            throw new EncryptionException(ErrorCodes.SigningKeyRequired, "This recipe signs the message; the sender's private signing key is required.", 400);
        if (!pem.Contains("PRIVATE KEY"))
            throw new EncryptionException(ErrorCodes.PublicKeyGivenAsPrivate, "This is a public key. Signing requires the private signing key (BEGIN PRIVATE KEY).", 400);
    }

    private static void EnsurePublic(string pem)
    {
        if (pem.Contains("PRIVATE KEY"))
            throw new EncryptionException(ErrorCodes.PrivateKeyGivenAsPublic, "This is a PRIVATE key. Enter the sender's public key (BEGIN PUBLIC KEY).", 400);
    }

    private static EncryptionException Invalid(bool isPrivate) => isPrivate
        ? new(ErrorCodes.InvalidPrivateKey, "The private signing key could not be read; paste the whole block starting with -----BEGIN PRIVATE KEY-----.", 400)
        : new(ErrorCodes.InvalidPublicKey, "The public key could not be read; paste the whole block starting with -----BEGIN PUBLIC KEY-----.", 400);

    /// <summary>
    /// Anahtar okunamadıysa başka bir algoritmaya mı ait, ona bakar: "bu anahtar ML-DSA-65,
    /// bu tarif SLH-DSA bekliyor" demek "okunamadı" demekten çok daha yardımcı.
    /// </summary>
    private static EncryptionException Unreadable(string pem, bool isPrivate, string expected)
    {
        string? actual = Identify(pem);
        return actual is null ? Invalid(isPrivate) : Mismatch(actual, expected);
    }

    private static string? Identify(string pem)
    {
        try { using var k = MLDsa.ImportFromPem(pem); return k.Algorithm.Name; } catch (Exception ex) when (ex is ArgumentException or CryptographicException or PlatformNotSupportedException) { }
        try { using var k = SlhDsa.ImportFromPem(pem); return k.Algorithm.Name; } catch (Exception ex) when (ex is ArgumentException or CryptographicException or PlatformNotSupportedException) { }
        try { using var k = MLKem.ImportFromPem(pem); return k.Algorithm.Name; } catch (Exception ex) when (ex is ArgumentException or CryptographicException or PlatformNotSupportedException) { }
        try { using var k = RSA.Create(); k.ImportFromPem(pem); return $"RSA-{k.KeySize}"; } catch (Exception ex) when (ex is ArgumentException or CryptographicException) { }
        return null;
    }

    private static EncryptionException Mismatch(string actual, string expected) =>
        new(ErrorCodes.KeyAlgorithmMismatch, $"This key is {actual}; this recipe signs with {expected}.", 400);

    private static void EnsureAvailable(bool available, string name)
    {
        if (!available)
            throw new EncryptionException(ErrorCodes.AlgorithmUnavailable, $"This operating system does not support {name}.", 400);
    }

    // ── FIPS 204 · ML-DSA-65 ─────────────────────────────────────────

    private sealed class MlDsaSigner : IRecipeSigner
    {
        private static readonly MLDsaAlgorithm P = MLDsaAlgorithm.MLDsa65;

        public RecipeSignature Id => RecipeSignature.MlDsa65;
        public string Name => P.Name;
        public bool Available => MLDsa.IsSupported;
        public int PublicKeyBytes => P.PublicKeySizeInBytes;     // 1952
        public int SignatureBytes => P.SignatureSizeInBytes;     // 3309

        public (string, string, byte[]) Generate()
        {
            EnsureAvailable(Available, Name);
            using var key = MLDsa.GenerateKey(P);
            return (key.ExportSubjectPublicKeyInfoPem(), key.ExportPkcs8PrivateKeyPem(), key.ExportMLDsaPublicKey());
        }

        public (byte[], byte[]) Sign(string privateKeyPem, byte[] data)
        {
            EnsureAvailable(Available, Name);
            EnsurePrivate(privateKeyPem);
            using var key = Import(privateKeyPem, isPrivate: true);
            return (key.SignData(data), key.ExportMLDsaPublicKey());
        }

        public bool Verify(byte[] rawPublicKey, byte[] data, byte[] signature)
        {
            EnsureAvailable(Available, Name);
            if (rawPublicKey.Length != PublicKeyBytes || signature.Length != SignatureBytes) return false;
            using var key = MLDsa.ImportMLDsaPublicKey(P, rawPublicKey);
            return key.VerifyData(data, signature);
        }

        public byte[] RawFromPublicPem(string publicKeyPem)
        {
            EnsureAvailable(Available, Name);
            EnsurePublic(publicKeyPem);
            using var key = Import(publicKeyPem, isPrivate: false);
            return key.ExportMLDsaPublicKey();
        }

        private static MLDsa Import(string pem, bool isPrivate)
        {
            MLDsa key;
            try { key = MLDsa.ImportFromPem(pem); }
            catch (Exception ex) when (ex is ArgumentException or CryptographicException) { throw Unreadable(pem, isPrivate, P.Name); }
            if (key.Algorithm != P)
            {
                string actual = key.Algorithm.Name;
                key.Dispose();
                throw Mismatch(actual, P.Name);
            }
            return key;
        }
    }

    // ── FIPS 205 · SLH-DSA-SHA2-128s / 128f ──────────────────────────

    private sealed class SlhDsaSigner(RecipeSignature id, SlhDsaAlgorithm p) : IRecipeSigner
    {
        public RecipeSignature Id => id;
        public string Name => p.Name;
        public bool Available => SlhDsa.IsSupported;
        public int PublicKeyBytes => p.PublicKeySizeInBytes;     // 32
        public int SignatureBytes => p.SignatureSizeInBytes;     // 7856 / 17088

        public (string, string, byte[]) Generate()
        {
            EnsureAvailable(Available, Name);
            using var key = SlhDsa.GenerateKey(p);
            return (key.ExportSubjectPublicKeyInfoPem(), key.ExportPkcs8PrivateKeyPem(), key.ExportSlhDsaPublicKey());
        }

        public (byte[], byte[]) Sign(string privateKeyPem, byte[] data)
        {
            EnsureAvailable(Available, Name);
            EnsurePrivate(privateKeyPem);
            using var key = Import(privateKeyPem, isPrivate: true);
            return (key.SignData(data), key.ExportSlhDsaPublicKey());
        }

        public bool Verify(byte[] rawPublicKey, byte[] data, byte[] signature)
        {
            EnsureAvailable(Available, Name);
            if (rawPublicKey.Length != PublicKeyBytes || signature.Length != SignatureBytes) return false;
            using var key = SlhDsa.ImportSlhDsaPublicKey(p, rawPublicKey);
            return key.VerifyData(data, signature);
        }

        public byte[] RawFromPublicPem(string publicKeyPem)
        {
            EnsureAvailable(Available, Name);
            EnsurePublic(publicKeyPem);
            using var key = Import(publicKeyPem, isPrivate: false);
            return key.ExportSlhDsaPublicKey();
        }

        private SlhDsa Import(string pem, bool isPrivate)
        {
            SlhDsa key;
            try { key = SlhDsa.ImportFromPem(pem); }
            catch (Exception ex) when (ex is ArgumentException or CryptographicException) { throw Unreadable(pem, isPrivate, p.Name); }
            if (key.Algorithm != p)
            {
                string actual = key.Algorithm.Name;
                key.Dispose();
                throw Mismatch(actual, p.Name);
            }
            return key;
        }
    }
}
