using Encryption.Core.Exceptions;
using Encryption.Domain.Enums;

namespace Encryption.Core.Rules.Business
{
    /// <summary>Parola ile şifreleme ve zarf çözme isteklerinin kuralları.</summary>
    public static class EncryptionRules
    {
        public static void EnsureTextNotEmpty(string? text)
        {
            if (string.IsNullOrEmpty(text))
                throw new EncryptionException(ErrorCodes.TextRequired, "A text to encrypt is required.", 400);
        }

        public static CipherAlgorithm EnsureAlgorithmDefined(byte id)
        {
            var algorithm = (CipherAlgorithm)id;

            if (!Enum.IsDefined(algorithm))
                throw new EncryptionException(ErrorCodes.UnknownAlgorithm, $"Unknown algorithm id: {id}.", 400);

            return algorithm;
        }

        public static string EnsureCipherTextNotEmpty(string? cipherHex)
        {
            if (string.IsNullOrWhiteSpace(cipherHex))
                throw new EncryptionException(ErrorCodes.CipherTextRequired, "A ciphertext to decrypt is required.", 400);

            return cipherHex;
        }

        public static string EnsurePasswordProvided(string? password)
        {
            if (string.IsNullOrEmpty(password))
                throw new EncryptionException(ErrorCodes.PasswordRequired, "This envelope is locked with a password.", 400);

            return password;
        }
    }
}
