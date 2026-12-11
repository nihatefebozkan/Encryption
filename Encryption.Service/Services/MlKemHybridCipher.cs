// ML-KEM'in kendisi (FIPS 203) kesinleşti; ama anahtarını PEM / PKCS#8 dosyası olarak
// yazma biçimi IETF'de hâlâ taslak. .NET bu yüzden o fonksiyonları "deneysel" (SYSLIB5006)
// işaretliyor. Bilerek ve sadece bu dosyada kapatıyoruz.
#pragma warning disable SYSLIB5006

using System.Security.Cryptography;
using System.Text;
using Encryption.Domain.Models;
using Encryption.Domain.Enums;
using Encryption.Domain.Interfaces;
using Encryption.Core.Exceptions;

namespace Encryption.Service.Services;

/// <summary>
/// ML-KEM hibrit şifreleme: ML-KEM-768 (kuantum sonrası) + AES-256-GCM.
///
/// RSA'dan farkı: RSA bizim ürettiğimiz bir veri anahtarını "kilitler".
/// ML-KEM ise anahtarı kendisi üretir ("kapsülleme"):
///   1. Gönderen, alıcının AÇIK anahtarıyla Encapsulate çağırır. İki şey çıkar:
///        - ortak sır (32 bayt)  → sadece gönderende kalır
///        - kapsül (1088 bayt)   → zarfa yazılır
///   2. Ortak sır HKDF'den geçer, AES-256 anahtarı olur; metin AES-256-GCM ile şifrelenir.
///   3. Alıcı, GİZLİ anahtarıyla kapsülü açar (Decapsulate) ve AYNI ortak sırrı elde eder.
///
///   zarf = [ sürüm | yöntem | kapsül 1088 | nonce 12 | şifreli metin | mühür 16 ]
///
/// Başlık ve kapsül AAD olarak mühre katılır.
///
/// Neden ML-KEM? RSA'nın güvenliği büyük sayıları çarpanlarına ayırmanın zorluğuna
/// dayanır; yeterince büyük bir kuantum bilgisayar bunu hızla yapabilir. ML-KEM
/// (FIPS 203) kafes problemlerine dayanır ve kuantum bilgisayara karşı da dayanıklı
/// kabul edilir.
///
/// DİKKAT: RSA'daki sınır burada da geçerli. Açık anahtar herkeste olabilir;
/// mühür "kimden geldi"yi kanıtlamaz. Bunun için dijital imza gerekir.
/// </summary>
public sealed class MlKemHybridCipher : IKeyPairCipher
{
    public static readonly MLKemAlgorithm Parameters = MLKemAlgorithm.MLKem768;
    public const int NonceSizeBytes = 12;
    public const int TagSizeBytes = 16;
    public const int AesKeyBytes = 32;
    private static readonly byte[] KeyInfo = Encoding.ASCII.GetBytes("MlKem768AesGcm v1 key");

    /// <summary>İşletim sistemi ML-KEM'i destekliyor mu? (Windows'ta yeni sürüm, Linux'ta OpenSSL 3.5+ gerekir.)</summary>
    public static bool IsSupported => MLKem.IsSupported;

    public static int CapsuleSizeBytes => Parameters.CiphertextSizeInBytes;   // 1088
    public static int SharedSecretBytes => Parameters.SharedSecretSizeInBytes; // 32

    public CipherAlgorithm Algorithm => CipherAlgorithm.MlKemAesGcm;
    public string DisplayName => "ML-KEM-768 + AES-256-GCM (kuantum sonrası)";

    public KeyPair GenerateKeyPair()
    {
        EnsureSupported();
        using var kem = MLKem.GenerateKey(Parameters);
        return new KeyPair(kem.ExportSubjectPublicKeyInfoPem(), kem.ExportPkcs8PrivateKeyPem());
    }

    public byte[] Encrypt(string publicKey, ReadOnlySpan<byte> plaintext)
    {
        using var kem = ImportPublic(publicKey);
        byte[] capsule = new byte[CapsuleSizeBytes];
        byte[] secret = new byte[SharedSecretBytes];
        kem.Encapsulate(capsule, secret);

        byte[] key = DeriveKey(secret);
        try
        {
            byte[] aad = [.. CipherEnvelope.Header(Algorithm), .. capsule];
            byte[] nonce = RandomNumberGenerator.GetBytes(NonceSizeBytes);
            byte[] ciphertext = new byte[plaintext.Length];
            byte[] tag = new byte[TagSizeBytes];
            using (var aes = new AesGcm(key, TagSizeBytes))
                aes.Encrypt(nonce, plaintext, ciphertext, tag, aad);
            return [.. aad, .. nonce, .. ciphertext, .. tag];
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public byte[] Decrypt(string privateKey, ReadOnlySpan<byte> envelope)
    {
        if (CipherEnvelope.Peek(envelope) != Algorithm)
            throw new EncryptionException(ErrorCodes.AlgorithmMismatch, "This envelope was produced with a different algorithm.", 400);

        var parts = Parse(envelope);
        using var kem = ImportPrivate(privateKey);

        // ML-KEM yanlış gizli anahtarda ya da değiştirilmiş kapsülde hata VERMEZ;
        // sessizce başka (rastgele görünen) bir sır döndürür ("örtük reddetme").
        // Yanlışlığı bir sonraki adımda AES-GCM mührü yakalar.
        byte[] secret = new byte[SharedSecretBytes];
        kem.Decapsulate(parts.Capsule, secret);
        byte[] key = DeriveKey(secret);
        try
        {
            byte[] plaintext = new byte[parts.Ciphertext.Length];
            using var aes = new AesGcm(key, TagSizeBytes);
            aes.Decrypt(parts.Nonce, parts.Ciphertext, parts.Tag, plaintext, parts.Aad);
            return plaintext;
        }
        catch (AuthenticationTagMismatchException)
        {
            throw new EncryptionException(ErrorCodes.AuthenticationFailed,
                "Seal verification failed: the private key does not belong to this envelope or the data was modified.", 400);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
            CryptographicOperations.ZeroMemory(key);
        }
    }

    /// <summary>Ortak sır → AES-256 anahtarı (HKDF, bu yönteme özel etiketle).</summary>
    public static byte[] DeriveKey(ReadOnlySpan<byte> sharedSecret) =>
        HKDF.DeriveKey(HashAlgorithmName.SHA256, sharedSecret.ToArray(), AesKeyBytes, salt: [], info: KeyInfo);

    /// <summary>Zarfın parçaları (eğitim ekranı da kullanır).</summary>
    public readonly ref struct Parts
    {
        public ReadOnlySpan<byte> Aad { get; init; }
        public ReadOnlySpan<byte> Capsule { get; init; }
        public ReadOnlySpan<byte> Nonce { get; init; }
        public ReadOnlySpan<byte> Ciphertext { get; init; }
        public ReadOnlySpan<byte> Tag { get; init; }
    }

    public static Parts Parse(ReadOnlySpan<byte> envelope)
    {
        int aadLength = CipherEnvelope.HeaderSize + CapsuleSizeBytes;
        if (envelope.Length < aadLength + NonceSizeBytes + TagSizeBytes)
            throw new EncryptionException(ErrorCodes.EnvelopeTooShort, "The ciphertext is too short or corrupted; make sure the whole value was copied.", 400);

        return new Parts
        {
            Aad = envelope[..aadLength],
            Capsule = envelope.Slice(CipherEnvelope.HeaderSize, CapsuleSizeBytes),
            Nonce = envelope.Slice(aadLength, NonceSizeBytes),
            Ciphertext = envelope[(aadLength + NonceSizeBytes)..^TagSizeBytes],
            Tag = envelope[^TagSizeBytes..]
        };
    }

    /// <summary>Açık anahtarın parmak izi: SHA-256'sının ilk 8 baytı (RSA'dakiyle aynı biçim).</summary>
    public static string Fingerprint(MLKem kem) =>
        string.Join(":", Convert.ToHexString(SHA256.HashData(kem.ExportSubjectPublicKeyInfo()))[..16].Chunk(2).Select(c => new string(c)));

    public static MLKem ImportPublic(string pem)
    {
        EnsureSupported();
        if (string.IsNullOrWhiteSpace(pem)) throw new EncryptionException(ErrorCodes.PublicKeyRequired, "Enter a public key or generate a new key pair.", 400);
        if (pem.Contains("PRIVATE KEY"))
            throw new EncryptionException(ErrorCodes.PrivateKeyGivenAsPublic, "This is a PRIVATE key. Encryption requires a public key (BEGIN PUBLIC KEY).", 400);
        return Import(pem, ErrorCodes.InvalidPublicKey, "The public key could not be read; paste the whole ML-KEM key starting with -----BEGIN PUBLIC KEY-----.");
    }

    public static MLKem ImportPrivate(string pem)
    {
        EnsureSupported();
        if (string.IsNullOrWhiteSpace(pem)) throw new EncryptionException(ErrorCodes.PrivateKeyRequired, "This envelope is locked with ML-KEM; a private key is required to decrypt it.", 400);
        if (!pem.Contains("PRIVATE KEY"))
            throw new EncryptionException(ErrorCodes.PublicKeyGivenAsPrivate, "This is a public key. Decryption requires a private key (BEGIN PRIVATE KEY); a public key can only lock, not open.", 400);
        return Import(pem, ErrorCodes.InvalidPrivateKey, "The private key could not be read; paste the whole ML-KEM key starting with -----BEGIN PRIVATE KEY-----.");
    }

    private static MLKem Import(string pem, string errorCode, string error)
    {
        MLKem kem;
        try
        {
            kem = MLKem.ImportFromPem(pem);
        }
        catch (Exception ex) when (ex is ArgumentException or CryptographicException)
        {
            throw new EncryptionException(errorCode, error + " (An RSA key does not work with ML-KEM.)", 400);
        }
        if (kem.Algorithm != Parameters)
        {
            string name = kem.Algorithm.Name;
            kem.Dispose();
            throw new EncryptionException(ErrorCodes.KeyAlgorithmMismatch, $"This key is {name}; this algorithm expects {Parameters.Name}.", 400);
        }
        return kem;
    }

    private static void EnsureSupported()
    {
        if (!IsSupported)
            throw new EncryptionException(ErrorCodes.AlgorithmUnavailable,
                "This operating system does not support ML-KEM. A current Windows 11 build (or OpenSSL 3.5+ on Linux) is required.", 400);
    }
}
