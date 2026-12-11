using Encryption.Core.Exceptions;
using Encryption.Domain.Enums;

namespace Encryption.Core.Rules.Business
{
    /// <summary>"NIST Standartları" isteklerinin kuralları.</summary>
    public static class NistRules
    {
        /// <summary>Gösterim metni için üst sınır: imzalar ve Argon2id sunucuyu meşgul etmesin.</summary>
        public const int MaxTextLength = 10_000;

        public static NistAlgorithm EnsureAlgorithmKnown(string? key)
        {
            if (!NistAlgorithmExtensions.TryParseWire(key, out var algorithm))
                throw new EncryptionException(ErrorCodes.UnknownAlgorithm, $"Unknown NIST algorithm: {key}.", 400);

            return algorithm;
        }

        public static string EnsureText(string? text)
        {
            if (string.IsNullOrEmpty(text))
                throw new EncryptionException(ErrorCodes.TextRequired, "A text is required.", 400);

            if (text.Length > MaxTextLength)
                throw new EncryptionException(ErrorCodes.BadRequest, $"The text may be at most {MaxTextLength} characters.", 400);

            return text;
        }

        /// <summary>Bozulacak parça bu algoritmada var mı? Boş değer "none" sayılır.</summary>
        public static string EnsureTamperTarget(string? tamper, IReadOnlyList<string> allowed)
        {
            string value = string.IsNullOrWhiteSpace(tamper) ? "none" : tamper.Trim().ToLowerInvariant();

            if (!allowed.Contains(value))
                throw new EncryptionException(ErrorCodes.BadRequest,
                    $"'{value}' cannot be tampered with here. Allowed: {string.Join(", ", allowed)}.", 400);

            return value;
        }

        /// <summary>Parametre kümesi bu algoritmada var mı? Boş değer ilk seçenek sayılır.</summary>
        public static string EnsureVariant(string? variant, IReadOnlyList<string> allowed)
        {
            if (allowed.Count == 0) return string.Empty;

            string value = string.IsNullOrWhiteSpace(variant) ? allowed[0] : variant.Trim().ToLowerInvariant();

            if (!allowed.Contains(value))
                throw new EncryptionException(ErrorCodes.BadRequest,
                    $"Unknown parameter set '{value}'. Allowed: {string.Join(", ", allowed)}.", 400);

            return value;
        }
    }
}
