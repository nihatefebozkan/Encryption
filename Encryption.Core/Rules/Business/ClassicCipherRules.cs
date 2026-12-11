using Encryption.Core.Exceptions;
using Encryption.Domain.Enums;

namespace Encryption.Core.Rules.Business
{
    /// <summary>
    /// Tarihî şifre isteklerinin kuralları. Anahtarın kendisi (kaydırma sayısı,
    /// anahtar kelime) ilgili şifre sınıfında doğrulanır.
    /// </summary>
    public static class ClassicCipherRules
    {
        public static void EnsureTextNotEmpty(string? text, bool decrypt)
        {
            if (string.IsNullOrEmpty(text))
                throw new EncryptionException(
                    ErrorCodes.TextRequired,
                    decrypt ? "A text to decrypt is required." : "A text to encrypt is required.",
                    400);
        }

        public static CipherAlgorithm EnsureAlgorithmDefined(byte id)
        {
            var algorithm = (CipherAlgorithm)id;

            if (!Enum.IsDefined(algorithm))
                throw new EncryptionException(ErrorCodes.UnknownAlgorithm, $"Unknown algorithm id: {id}.", 400);

            return algorithm;
        }
    }
}
