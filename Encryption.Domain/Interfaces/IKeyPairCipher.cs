using Encryption.Domain.Models;

namespace Encryption.Domain.Interfaces;

/// <summary>
/// Açık/gizli anahtar çiftiyle çalışan yöntemler (RSA, ML-KEM).
/// Herkes açık anahtarla şifreleyebilir; sadece gizli anahtarın sahibi çözebilir.
/// </summary>
public interface IKeyPairCipher : ICipher
{
    KeyPair GenerateKeyPair();
    byte[] Encrypt(string publicKey, ReadOnlySpan<byte> plaintext);
    byte[] Decrypt(string privateKey, ReadOnlySpan<byte> envelope);
}
