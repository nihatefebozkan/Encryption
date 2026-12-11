using Encryption.Core.Exceptions;
using Encryption.Domain.Enums;
using Encryption.Domain.Interfaces;
using Encryption.Domain.Models;

namespace Encryption.Service.Services;

/// <summary>
/// Yöntem numarası → yöntemin kendisi. Yeni bir yöntem eklemek için tek
/// yapılacak şey, aşağıdaki listeye bir satır eklemek.
/// </summary>
public sealed class CipherRegistry : ICipherRegistry
{
    private readonly Dictionary<CipherAlgorithm, ICipher> _ciphers =
        new ICipher[]
        {
            new MyFeistelHmac(),
            new AesGcmCipher(),
            new ChaChaCipher(),
            new CaesarCipher(),
            new VigenereCipher(),
            new RsaHybridCipher(),
            new MlKemHybridCipher(),
        }.ToDictionary(c => c.Algorithm);

    public IReadOnlyCollection<ICipher> All => _ciphers.Values;

    public T Get<T>(CipherAlgorithm algorithm) where T : class, ICipher =>
        _ciphers.TryGetValue(algorithm, out var cipher)
            ? cipher as T ?? throw new EncryptionException(ErrorCodes.AlgorithmNotSupported, $"{cipher.DisplayName} does not support this operation.", 400)
            : throw new EncryptionException(ErrorCodes.UnknownAlgorithm, $"The algorithm {algorithm} has not been registered.", 400);

    /// <summary>Şifreli metnin başlığına bakıp doğru yöntemle çözer.</summary>
    public byte[] DecryptWithPassword(string password, ReadOnlySpan<byte> envelope) =>
        Get<IPasswordCipher>(CipherEnvelope.Peek(envelope)).Decrypt(password, envelope);
}
