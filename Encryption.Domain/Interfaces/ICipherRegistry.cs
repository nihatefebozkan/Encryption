using Encryption.Domain.Enums;

namespace Encryption.Domain.Interfaces;

/// <summary>
/// Yöntem numarası → yöntemin kendisi. Yeni bir yöntem eklemek için tek
/// yapılacak şey, kayıt listesine bir satır eklemek.
/// </summary>
public interface ICipherRegistry
{
    IReadOnlyCollection<ICipher> All { get; }

    /// <summary>İstenen yöntemi verilen arayüz tipinde döndürür; desteklemiyorsa hata verir.</summary>
    T Get<T>(CipherAlgorithm algorithm) where T : class, ICipher;

    /// <summary>Şifreli metnin başlığına bakıp doğru yöntemle çözer.</summary>
    byte[] DecryptWithPassword(string password, ReadOnlySpan<byte> envelope);
}
