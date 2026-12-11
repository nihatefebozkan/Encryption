namespace Encryption.Core.Exceptions
{
    /// <summary>
    /// Hata kodları. Arayüz bu kodları kendi dil dosyasındaki metinle eşleştirir,
    /// bu yüzden bir kod yayımlandıktan sonra adı değiştirilmez.
    /// </summary>
    public class ErrorCodes
    {
        public const string GenericException = "ENCRYPTION_GENERIC_EXCEPTION";
        public const string InternalServerError = "INTERNAL_SERVER_ERROR";
        public const string BadRequest = "BAD_REQUEST";

        // Girdi
        public const string TextRequired = "TEXT_REQUIRED";
        public const string PasswordRequired = "PASSWORD_REQUIRED";
        public const string CipherTextRequired = "CIPHERTEXT_REQUIRED";
        public const string InvalidHex = "INVALID_HEX";

        // Yöntem seçimi
        public const string UnknownAlgorithm = "UNKNOWN_ALGORITHM";
        public const string AlgorithmNotSupported = "ALGORITHM_NOT_SUPPORTED";
        public const string AlgorithmUnavailable = "ALGORITHM_UNAVAILABLE";
        public const string AlgorithmMismatch = "ALGORITHM_MISMATCH";
        public const string FlowNotAvailable = "FLOW_NOT_AVAILABLE";

        // Zarf
        public const string EnvelopeTooShort = "ENVELOPE_TOO_SHORT";
        public const string UnknownEnvelopeVersion = "UNKNOWN_ENVELOPE_VERSION";
        public const string UnknownAlgorithmId = "UNKNOWN_ALGORITHM_ID";

        // Mühür
        public const string AuthenticationFailed = "AUTHENTICATION_FAILED";
        public const string KeyUnwrapFailed = "KEY_UNWRAP_FAILED";

        // Anahtarlar
        public const string PublicKeyRequired = "PUBLIC_KEY_REQUIRED";
        public const string PrivateKeyRequired = "PRIVATE_KEY_REQUIRED";
        public const string PrivateKeyGivenAsPublic = "PRIVATE_KEY_GIVEN_AS_PUBLIC";
        public const string PublicKeyGivenAsPrivate = "PUBLIC_KEY_GIVEN_AS_PRIVATE";
        public const string InvalidPublicKey = "INVALID_PUBLIC_KEY";
        public const string InvalidPrivateKey = "INVALID_PRIVATE_KEY";
        public const string KeyTooSmall = "KEY_TOO_SMALL";
        public const string KeyAlgorithmMismatch = "KEY_ALGORITHM_MISMATCH";

        // İmza (Kendi Şifreni Kur)
        public const string SigningKeyRequired = "SIGNING_KEY_REQUIRED";
        public const string SignatureInvalid = "SIGNATURE_INVALID";
        public const string SenderMismatch = "SENDER_MISMATCH";
        public const string RecipeEnvelope = "RECIPE_ENVELOPE";

        // Tarihî şifreler
        public const string InvalidCaesarKey = "INVALID_CAESAR_KEY";
        public const string InvalidVigenereKey = "INVALID_VIGENERE_KEY";
        public const string IdentityVigenereKey = "IDENTITY_VIGENERE_KEY";

        // Anahtar türetme
        public const string InvalidSalt = "INVALID_SALT";
        public const string InvalidKeySize = "INVALID_KEY_SIZE";
        public const string CounterOverflow = "COUNTER_OVERFLOW";
    }
}
