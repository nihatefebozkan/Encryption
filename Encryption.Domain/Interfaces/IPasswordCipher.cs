namespace Encryption.Domain.Interfaces;

/// <summary>
/// Parola ile çalışan yöntemler (kendi şifremiz, AES-GCM, ChaCha20-Poly1305).
/// Girdi ve çıktı zarflıdır: [sürüm | yöntem no | yönteme özel içerik].
/// </summary>
public interface IPasswordCipher : ICipher
{
    byte[] Encrypt(string password, ReadOnlySpan<byte> plaintext);

    /// <summary>
    /// Mühür doğrulanamazsa (parola yanlış ya da veri değiştirilmiş)
    /// <see cref="System.Security.Cryptography.CryptographicException"/> fırlatır
    /// ve düz metnin hiçbir parçasını döndürmez.
    /// </summary>
    byte[] Decrypt(string password, ReadOnlySpan<byte> envelope);
}
