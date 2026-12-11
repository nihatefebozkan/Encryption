using Encryption.Core.Exceptions;
using Encryption.Domain.Enums;

namespace Encryption.Core.Rules.Business
{
    /// <summary>
    /// Açık/gizli anahtar isteklerinin kuralları. PEM'in gerçekten okunup
    /// okunmadığını yöntemin kendisi doğrular; buradaki kurallar isteğin biçimiyle
    /// ilgilenir.
    /// </summary>
    public static class KeyPairRules
    {
        public static CipherAlgorithm EnsureAlgorithmDefined(byte id)
        {
            var algorithm = (CipherAlgorithm)id;

            if (!Enum.IsDefined(algorithm))
                throw new EncryptionException(ErrorCodes.UnknownAlgorithm, $"Unknown algorithm id: {id}.", 400);

            return algorithm;
        }

        public static string EnsurePublicKeyProvided(string? publicKey)
        {
            if (string.IsNullOrWhiteSpace(publicKey))
                throw new EncryptionException(ErrorCodes.PublicKeyRequired, "A public key is required.", 400);

            return publicKey;
        }

        public static string EnsurePrivateKeyProvided(string? privateKey)
        {
            if (string.IsNullOrWhiteSpace(privateKey))
                throw new EncryptionException(ErrorCodes.PrivateKeyRequired, "A private key is required to decrypt this envelope.", 400);

            return privateKey;
        }
    }
}
