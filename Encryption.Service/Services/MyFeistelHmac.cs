using System.Buffers.Binary;
using System.Security.Cryptography;
using Encryption.Domain.Models;
using Encryption.Domain.Enums;
using Encryption.Domain.Interfaces;
using Encryption.Core.Exceptions;

namespace Encryption.Service.Services;

/// <summary>
/// Kendi 16 turlu Feistel şifremiz, CTR modu + HMAC-SHA256 mühürüyle (Encrypt-then-MAC).
/// Kırmızı takımın 1 numaralı bulgusunun (bütünlük yok → anahtarsız sahtecilik) düzeltmesi.
///
///   zarf = [ sürüm | yöntem | tuz 16 | nonce 4 | şifreli metin | HMAC 32 ]
///                                                                 └─ önceki her şeyin mührü
///
/// Anahtarlar: parola + tuz ──Argon2id──► ana anahtar 32B ──HKDF──┬─► şifreleme anahtarı 16B
///                                                                └─► mühür anahtarı 32B
/// İki iş için iki ayrı anahtar kullanılır; biri sızsa bile diğerini vermez.
/// </summary>
public sealed class MyFeistelHmac : IPasswordCipher
{
    public const int TagSizeBytes = 32;
    private const int MasterKeyBytes = 32;
    private const int MacKeyBytes = 32;

    private static readonly byte[] EncInfo = "MyFeistel v1 enc"u8.ToArray();
    private static readonly byte[] MacInfo = "MyFeistel v1 mac"u8.ToArray();

    public CipherAlgorithm Algorithm => CipherAlgorithm.MyFeistel;
    public string DisplayName => "Kendi şifremiz (Feistel + HMAC)";

    public byte[] Encrypt(string password, ReadOnlySpan<byte> plaintext)
    {
        byte[] salt = PasswordKey.NewSalt();
        var (encKey, macKey) = DeriveKeys(password, salt);

        byte[] body = CtrMode.Encrypt(new FeistelCipher(encKey), plaintext);   // [nonce 4 | şifreli]
        byte[] sealedPart = [.. CipherEnvelope.Header(Algorithm), .. salt, .. body];
        byte[] tag = HMACSHA256.HashData(macKey, sealedPart);

        CryptographicOperations.ZeroMemory(encKey);
        CryptographicOperations.ZeroMemory(macKey);
        return [.. sealedPart, .. tag];
    }

    public byte[] Decrypt(string password, ReadOnlySpan<byte> envelope)
    {
        if (CipherEnvelope.Peek(envelope) != Algorithm)
            throw new EncryptionException(ErrorCodes.AlgorithmMismatch, "This envelope was produced with a different algorithm.", 400);

        int minLength = CipherEnvelope.HeaderSize + PasswordKey.SaltSizeBytes + CtrMode.NonceSizeBytes + TagSizeBytes;
        if (envelope.Length < minLength)
            throw new EncryptionException(ErrorCodes.EnvelopeTooShort, "The ciphertext is too short; make sure the whole value was copied.", 400);

        ReadOnlySpan<byte> sealedPart = envelope[..^TagSizeBytes];
        ReadOnlySpan<byte> tag = envelope[^TagSizeBytes..];
        ReadOnlySpan<byte> salt = sealedPart.Slice(CipherEnvelope.HeaderSize, PasswordKey.SaltSizeBytes);
        ReadOnlySpan<byte> body = sealedPart[(CipherEnvelope.HeaderSize + PasswordKey.SaltSizeBytes)..];

        var (encKey, macKey) = DeriveKeys(password, salt);
        try
        {
            // ÖNCE mühür: doğrulanmadan tek bir bayt bile çözülmez.
            byte[] expected = HMACSHA256.HashData(macKey, sealedPart);
            if (!CryptographicOperations.FixedTimeEquals(expected, tag))
                throw new EncryptionException(ErrorCodes.AuthenticationFailed,
                    "Seal verification failed: wrong password or the ciphertext was modified.", 400);

            return CtrMode.Decrypt(new FeistelCipher(encKey), body);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(encKey);
            CryptographicOperations.ZeroMemory(macKey);
        }
    }

    /// <summary>Parola + tuz → (şifreleme anahtarı, mühür anahtarı). Web akış ekranı da bunu kullanır.</summary>
    public static (byte[] EncKey, byte[] MacKey) DeriveKeys(string password, ReadOnlySpan<byte> salt)
    {
        byte[] master = PasswordKey.DeriveBytes(password, salt, MasterKeyBytes);
        try
        {
            byte[] enc = HKDF.Expand(HashAlgorithmName.SHA256, master, KeySchedule.KeySizeBytes, EncInfo);
            byte[] mac = HKDF.Expand(HashAlgorithmName.SHA256, master, MacKeyBytes, MacInfo);
            return (enc, mac);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(master);
        }
    }
}
