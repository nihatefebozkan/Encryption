using System.Security.Cryptography;
using Encryption.Domain.Models;
using Encryption.Domain.Enums;
using Encryption.Domain.Interfaces;
using Encryption.Core.Exceptions;

namespace Encryption.Service.Services;

/// <summary>
/// ChaCha20-Poly1305: modern akış şifresi (ChaCha20) + mühür (Poly1305). RFC 8439.
/// Blok şifre değildir; sadece toplama, döndürme ve XOR (ARX) kullanır. Bu yüzden
/// AES donanım desteği olmayan cihazlarda (eski telefonlar, küçük işlemciler) hızlıdır
/// ve tablo kullanmadığı için önbellek-zamanlama saldırılarına doğal olarak dayanıklıdır.
///
///   zarf = [ sürüm | yöntem | tuz 16 | nonce 12 | şifreli metin | mühür 16 ]
///
/// Başlık ve tuz AAD olarak mühre katılır (AES-GCM ile aynı düzen).
/// Anahtar: parola + tuz ──Argon2id──► ana anahtar 32B ──HKDF──► ChaCha20 anahtarı 32B
/// </summary>
public sealed class ChaChaCipher : IPasswordCipher
{
    public const int NonceSizeBytes = 12;
    public const int TagSizeBytes = 16;
    private const int KeySizeBytes = 32;

    private static readonly byte[] KeyInfo = "ChaCha20Poly1305 v1 key"u8.ToArray();

    public CipherAlgorithm Algorithm => CipherAlgorithm.ChaCha20Poly1305;
    public string DisplayName => "ChaCha20-Poly1305";

    /// <summary>İşletim sistemi bu yöntemi destekliyor mu? (Windows 10+, güncel Linux/macOS: evet)</summary>
    public static bool IsSupported => ChaCha20Poly1305.IsSupported;

    public byte[] Encrypt(string password, ReadOnlySpan<byte> plaintext)
    {
        EnsureSupported();
        byte[] salt = PasswordKey.NewSalt();
        byte[] nonce = RandomNumberGenerator.GetBytes(NonceSizeBytes);
        byte[] aad = [.. CipherEnvelope.Header(Algorithm), .. salt];

        byte[] ciphertext = new byte[plaintext.Length];
        byte[] tag = new byte[TagSizeBytes];

        byte[] key = DeriveKey(password, salt);
        try
        {
            using var chacha = new ChaCha20Poly1305(key);
            chacha.Encrypt(nonce, plaintext, ciphertext, tag, aad);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }

        return [.. aad, .. nonce, .. ciphertext, .. tag];
    }

    public byte[] Decrypt(string password, ReadOnlySpan<byte> envelope)
    {
        EnsureSupported();
        if (CipherEnvelope.Peek(envelope) != Algorithm)
            throw new EncryptionException(ErrorCodes.AlgorithmMismatch, "This envelope was produced with a different algorithm.", 400);

        int aadLength = CipherEnvelope.HeaderSize + PasswordKey.SaltSizeBytes;
        if (envelope.Length < aadLength + NonceSizeBytes + TagSizeBytes)
            throw new EncryptionException(ErrorCodes.EnvelopeTooShort, "The ciphertext is too short; make sure the whole value was copied.", 400);

        ReadOnlySpan<byte> aad = envelope[..aadLength];
        ReadOnlySpan<byte> salt = envelope.Slice(CipherEnvelope.HeaderSize, PasswordKey.SaltSizeBytes);
        ReadOnlySpan<byte> nonce = envelope.Slice(aadLength, NonceSizeBytes);
        ReadOnlySpan<byte> ciphertext = envelope[(aadLength + NonceSizeBytes)..^TagSizeBytes];
        ReadOnlySpan<byte> tag = envelope[^TagSizeBytes..];

        byte[] plaintext = new byte[ciphertext.Length];
        byte[] key = DeriveKey(password, salt);
        try
        {
            using var chacha = new ChaCha20Poly1305(key);
            chacha.Decrypt(nonce, ciphertext, tag, plaintext, aad);
            return plaintext;
        }
        catch (AuthenticationTagMismatchException)
        {
            throw new EncryptionException(ErrorCodes.AuthenticationFailed, "Seal verification failed: wrong password or the ciphertext was modified.", 400);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private static void EnsureSupported()
    {
        if (!IsSupported)
            throw new EncryptionException(ErrorCodes.AlgorithmUnavailable, "This operating system does not support ChaCha20-Poly1305.", 400);
    }

    /// <summary>Parola + tuz → bu yöntemin anahtarı. Web akış ekranı da bunu kullanır.</summary>
    public static byte[] DeriveKey(string password, ReadOnlySpan<byte> salt)
    {
        byte[] master = PasswordKey.DeriveBytes(password, salt, 32);
        try { return HKDF.Expand(HashAlgorithmName.SHA256, master, KeySizeBytes, KeyInfo); }
        finally { CryptographicOperations.ZeroMemory(master); }
    }
}
