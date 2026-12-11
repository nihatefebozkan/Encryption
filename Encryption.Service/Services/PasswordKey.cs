using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;
using Encryption.Core.Exceptions;

namespace Encryption.Service.Services;

/// <summary>
/// Parola → 128 bit anahtar (Argon2id, RFC 9106).
/// Ayarlar OWASP'ın önerdiği tabandır: 19 MiB bellek, 2 tekrar, 1 iş parçacığı.
/// Tuz her şifrelemede rastgele üretilir ve çıktının başına yazılır.
/// </summary>
public static class PasswordKey
{
    public const string Algorithm = "Argon2id";
    public const int SaltSizeBytes = 16;
    public const int MemoryKiB = 19_456;   // 19 MiB
    public const int Iterations = 2;
    public const int Parallelism = 1;

    public static byte[] Derive(string password, ReadOnlySpan<byte> salt) =>
        DeriveBytes(password, salt, KeySchedule.KeySizeBytes);

    /// <summary>
    /// Parola + tuz → istenen uzunlukta ana anahtar. Yöntemler bu ana anahtarı
    /// HKDF ile kendi alt anahtarlarına (şifreleme, mühür…) böler.
    /// </summary>
    public static byte[] DeriveBytes(string password, ReadOnlySpan<byte> salt, int outputBytes)
    {
        if (string.IsNullOrEmpty(password))
            throw new EncryptionException(ErrorCodes.PasswordRequired, "The password cannot be empty.", 400);
        if (salt.Length != SaltSizeBytes)
            throw new EncryptionException(ErrorCodes.InvalidSalt, $"The salt must be {SaltSizeBytes} bytes.", 400);

        return Argon2id(Encoding.UTF8.GetBytes(password), salt.ToArray(),
            MemoryKiB, Iterations, Parallelism, outputBytes);
    }

    /// <summary>Ham Argon2id. Gizli değer ve ek veri yalnızca RFC test vektörü için.</summary>
    public static byte[] Argon2id(byte[] password, byte[] salt, int memoryKiB, int iterations,
        int parallelism, int outputBytes, byte[]? secret = null, byte[]? associatedData = null)
    {
        using var argon = new Konscious.Security.Cryptography.Argon2id(password)
        {
            Salt = salt,
            MemorySize = memoryKiB,
            Iterations = iterations,
            DegreeOfParallelism = parallelism,
            KnownSecret = secret,
            AssociatedData = associatedData
        };
        return argon.GetBytes(outputBytes);
    }

    public static byte[] NewSalt() => RandomNumberGenerator.GetBytes(SaltSizeBytes);

    /// <summary>Çıktı: [tuz 16B | nonce 4B | şifreli metin]</summary>
    public static byte[] Encrypt(string password, ReadOnlySpan<byte> plain)
    {
        byte[] salt = NewSalt();
        var cipher = new FeistelCipher(Derive(password, salt));
        return [.. salt, .. CtrMode.Encrypt(cipher, plain)];
    }

    public static byte[] Decrypt(string password, ReadOnlySpan<byte> data)
    {
        if (data.Length < SaltSizeBytes + CtrMode.NonceSizeBytes)
            throw new EncryptionException(ErrorCodes.EnvelopeTooShort, "The data is too short: it cannot even hold the salt and the nonce.", 400);

        var cipher = new FeistelCipher(Derive(password, data[..SaltSizeBytes]));
        return CtrMode.Decrypt(cipher, data[SaltSizeBytes..]);
    }
}
