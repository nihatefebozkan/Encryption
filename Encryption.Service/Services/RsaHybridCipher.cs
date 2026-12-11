using System.Buffers.Binary;
using System.Security.Cryptography;
using Encryption.Domain.Models;
using Encryption.Domain.Enums;
using Encryption.Domain.Interfaces;
using Encryption.Core.Exceptions;

namespace Encryption.Service.Services;

/// <summary>
/// RSA hibrit şifreleme: RSA-OAEP (SHA-256) + AES-256-GCM.
///
/// RSA uzun metni doğrudan şifreleyemez (3072 bitlik anahtarla en fazla ~318 bayt)
/// ve yavaştır. Bu yüzden:
///   1. Her mesaj için rastgele 32 baytlık bir "veri anahtarı" üretilir.
///   2. Metin bu veri anahtarıyla AES-256-GCM ile şifrelenir (hızlı, mühürlü).
///   3. Veri anahtarı, alıcının AÇIK anahtarıyla RSA-OAEP ile kilitlenir.
/// Çözmek için önce kilitli veri anahtarı GİZLİ anahtarla açılır, sonra metin çözülür.
///
///   zarf = [ sürüm | yöntem | kilit boyu 2 | kilitli veri anahtarı | nonce 12 | şifreli metin | mühür 16 ]
///
/// Başlık, kilit boyu ve kilitli anahtar AAD olarak mühre katılır.
///
/// DİKKAT: Açık anahtar herkeste olabilir; yani HERKES bu anahtarla geçerli bir
/// şifreli metin üretebilir. Mühür "yolda değiştirilmedi"yi kanıtlar, "kimden geldi"yi
/// kanıtlamaz. Gönderenin kim olduğunu kanıtlamak için dijital imza gerekir.
/// </summary>
public sealed class RsaHybridCipher : IKeyPairCipher
{
    public const int DefaultKeyBits = 3072;
    public const int MinKeyBits = 2048;
    public const int DataKeyBytes = 32;     // AES-256
    public const int NonceSizeBytes = 12;
    public const int TagSizeBytes = 16;
    private const int LengthFieldBytes = 2;

    private static readonly RSAEncryptionPadding Padding = RSAEncryptionPadding.OaepSHA256;

    public CipherAlgorithm Algorithm => CipherAlgorithm.RsaOaepAesGcm;
    public string DisplayName => "RSA-3072 + AES-256-GCM (hibrit)";

    public KeyPair GenerateKeyPair() => GenerateKeyPair(DefaultKeyBits);

    public static KeyPair GenerateKeyPair(int bits)
    {
        if (bits < MinKeyBits) throw new EncryptionException(ErrorCodes.KeyTooSmall, $"An RSA key must be at least {MinKeyBits} bits.", 400);
        using var rsa = RSA.Create(bits);
        return new KeyPair(rsa.ExportSubjectPublicKeyInfoPem(), rsa.ExportPkcs8PrivateKeyPem());
    }

    public byte[] Encrypt(string publicKey, ReadOnlySpan<byte> plaintext)
    {
        using var rsa = ImportPublic(publicKey);

        byte[] dataKey = RandomNumberGenerator.GetBytes(DataKeyBytes);
        try
        {
            byte[] wrapped = rsa.Encrypt(dataKey, Padding);
            byte[] length = new byte[LengthFieldBytes];
            BinaryPrimitives.WriteUInt16BigEndian(length, (ushort)wrapped.Length);
            byte[] aad = [.. CipherEnvelope.Header(Algorithm), .. length, .. wrapped];

            byte[] nonce = RandomNumberGenerator.GetBytes(NonceSizeBytes);
            byte[] ciphertext = new byte[plaintext.Length];
            byte[] tag = new byte[TagSizeBytes];
            using (var aes = new AesGcm(dataKey, TagSizeBytes))
                aes.Encrypt(nonce, plaintext, ciphertext, tag, aad);

            return [.. aad, .. nonce, .. ciphertext, .. tag];
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }
    }

    public byte[] Decrypt(string privateKey, ReadOnlySpan<byte> envelope)
    {
        if (CipherEnvelope.Peek(envelope) != Algorithm)
            throw new EncryptionException(ErrorCodes.AlgorithmMismatch, "This envelope was produced with a different algorithm.", 400);

        var parts = Parse(envelope);
        using var rsa = ImportPrivate(privateKey);

        byte[] dataKey;
        try
        {
            dataKey = rsa.Decrypt(parts.Wrapped.ToArray(), Padding);
        }
        catch (CryptographicException)
        {
            throw new EncryptionException(ErrorCodes.KeyUnwrapFailed,
                "The wrapped key could not be opened: the private key does not belong to this envelope or the data was modified.", 400);
        }

        try
        {
            if (dataKey.Length != DataKeyBytes)
                throw new EncryptionException(ErrorCodes.AuthenticationFailed, "The unwrapped key has an unexpected length: the data was modified.", 400);

            byte[] plaintext = new byte[parts.Ciphertext.Length];
            using var aes = new AesGcm(dataKey, TagSizeBytes);
            aes.Decrypt(parts.Nonce, parts.Ciphertext, parts.Tag, plaintext, parts.Aad);
            return plaintext;
        }
        catch (AuthenticationTagMismatchException)
        {
            throw new EncryptionException(ErrorCodes.AuthenticationFailed, "Seal verification failed: the ciphertext was modified.", 400);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(dataKey);
        }
    }

    /// <summary>Zarfın parçaları (eğitim ekranı da kullanır).</summary>
    public readonly ref struct Parts
    {
        public ReadOnlySpan<byte> Aad { get; init; }
        public ReadOnlySpan<byte> Wrapped { get; init; }
        public ReadOnlySpan<byte> Nonce { get; init; }
        public ReadOnlySpan<byte> Ciphertext { get; init; }
        public ReadOnlySpan<byte> Tag { get; init; }
    }

    public static Parts Parse(ReadOnlySpan<byte> envelope)
    {
        int lenStart = CipherEnvelope.HeaderSize;
        if (envelope.Length < lenStart + LengthFieldBytes)
            throw new EncryptionException(ErrorCodes.EnvelopeTooShort, "The ciphertext is too short; make sure the whole value was copied.", 400);

        int wrappedLength = BinaryPrimitives.ReadUInt16BigEndian(envelope.Slice(lenStart, LengthFieldBytes));
        int aadLength = lenStart + LengthFieldBytes + wrappedLength;
        if (wrappedLength < MinKeyBits / 8 || envelope.Length < aadLength + NonceSizeBytes + TagSizeBytes)
            throw new EncryptionException(ErrorCodes.EnvelopeTooShort, "The ciphertext is too short or corrupted; make sure the whole value was copied.", 400);

        return new Parts
        {
            Aad = envelope[..aadLength],
            Wrapped = envelope.Slice(lenStart + LengthFieldBytes, wrappedLength),
            Nonce = envelope.Slice(aadLength, NonceSizeBytes),
            Ciphertext = envelope[(aadLength + NonceSizeBytes)..^TagSizeBytes],
            Tag = envelope[^TagSizeBytes..]
        };
    }

    /// <summary>
    /// Açık anahtarın parmak izi: SHA-256'sının ilk 8 baytı. İki anahtarın aynı
    /// çifte ait olup olmadığını gözle karşılaştırmak için.
    /// </summary>
    public static string Fingerprint(RSA rsa) =>
        string.Join(":", Convert.ToHexString(SHA256.HashData(rsa.ExportSubjectPublicKeyInfo()))[..16].Chunk(2).Select(c => new string(c)));

    public static RSA ImportPublic(string pem)
    {
        if (string.IsNullOrWhiteSpace(pem)) throw new EncryptionException(ErrorCodes.PublicKeyRequired, "Enter a public key or generate a new key pair.", 400);
        if (pem.Contains("PRIVATE KEY"))
            throw new EncryptionException(ErrorCodes.PrivateKeyGivenAsPublic, "This is a PRIVATE key. Encryption requires a public key (BEGIN PUBLIC KEY).", 400);
        return Import(pem, ErrorCodes.InvalidPublicKey, "The public key could not be read; paste the whole block starting with -----BEGIN PUBLIC KEY-----.");
    }

    public static RSA ImportPrivate(string pem)
    {
        if (string.IsNullOrWhiteSpace(pem)) throw new EncryptionException(ErrorCodes.PrivateKeyRequired, "This envelope is locked with RSA; a private key is required to decrypt it.", 400);
        if (!pem.Contains("PRIVATE KEY"))
            throw new EncryptionException(ErrorCodes.PublicKeyGivenAsPrivate, "This is a public key. Decryption requires a private key (BEGIN PRIVATE KEY); a public key can only lock, not open.", 400);
        return Import(pem, ErrorCodes.InvalidPrivateKey, "The private key could not be read; paste the whole block starting with -----BEGIN PRIVATE KEY-----.");
    }

    private static RSA Import(string pem, string errorCode, string error)
    {
        var rsa = RSA.Create();
        try
        {
            rsa.ImportFromPem(pem);
        }
        catch (Exception ex) when (ex is ArgumentException or CryptographicException)
        {
            rsa.Dispose();
            throw new EncryptionException(errorCode, error, 400);
        }
        if (rsa.KeySize < MinKeyBits)
        {
            int bits = rsa.KeySize;
            rsa.Dispose();
            throw new EncryptionException(ErrorCodes.KeyTooSmall, $"This RSA key is {bits} bits; at least {MinKeyBits} bits are required.", 400);
        }
        return rsa;
    }
}
