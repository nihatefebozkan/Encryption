using Encryption.Core.Exceptions;
using Encryption.Domain.Enums;

namespace Encryption.Core.Rules.Business
{
    /// <summary>"Kendi Şifreni Kur" isteklerinin kuralları.</summary>
    public static class RecipeRules
    {
        public static RecipeKeySource EnsureKeySource(byte id)
        {
            var value = (RecipeKeySource)id;
            if (!Enum.IsDefined(value))
                throw new EncryptionException(ErrorCodes.UnknownAlgorithm, $"Unknown key source: {id}.", 400);
            return value;
        }

        public static RecipeCipher EnsureCipher(byte id)
        {
            var value = (RecipeCipher)id;
            if (!Enum.IsDefined(value))
                throw new EncryptionException(ErrorCodes.UnknownAlgorithm, $"Unknown cipher: {id}.", 400);
            return value;
        }

        public static RecipeSignature EnsureSignature(byte id)
        {
            var value = (RecipeSignature)id;
            if (!Enum.IsDefined(value))
                throw new EncryptionException(ErrorCodes.UnknownAlgorithm, $"Unknown signature: {id}.", 400);
            return value;
        }

        /// <summary>İmza anahtarı üretirken "imzasız" seçilemez.</summary>
        public static RecipeSignature EnsureRealSignature(byte id)
        {
            var value = EnsureSignature(id);
            if (value == RecipeSignature.None)
                throw new EncryptionException(ErrorCodes.BadRequest, "Choose a signature algorithm to generate a signing key.", 400);
            return value;
        }

        public static string EnsureSigningKeyProvided(string? signingKey)
        {
            if (string.IsNullOrWhiteSpace(signingKey))
                throw new EncryptionException(ErrorCodes.SigningKeyRequired, "This recipe signs the message; the sender's private signing key is required.", 400);
            return signingKey;
        }

        public static int EnsureTextBytes(int textBytes)
        {
            if (textBytes is < 0 or > 1_000_000)
                throw new EncryptionException(ErrorCodes.BadRequest, "The text size must be between 0 and 1,000,000 bytes.", 400);
            return textBytes;
        }

        /// <summary>Karşılaştırma bütün tarifleri çalıştırır; metin boyu daha sıkı sınırlanır.</summary>
        public static int EnsureCompareTextBytes(int textBytes)
        {
            if (textBytes is < 1 or > 262_144)
                throw new EncryptionException(ErrorCodes.BadRequest, "The text size must be between 1 and 262,144 bytes.", 400);
            return textBytes;
        }
    }
}
