using Encryption.Domain.Enums;

namespace Encryption.Domain.Interfaces;

/// <summary>Bütün yöntemlerin ortak kimliği: numarası ve ekranda görünen adı.</summary>
public interface ICipher
{
    CipherAlgorithm Algorithm { get; }
    string DisplayName { get; }
}
