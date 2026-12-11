using Encryption.Domain.Models;

namespace Encryption.Core.Exceptions
{
    /// <summary>
    /// Beklenen hata. <see cref="ErrorModel"/> taşır; middleware bunu olduğu gibi
    /// cevaba yazar, arayüz de <c>ErrorCode</c> ile kendi dilindeki metni bulur.
    /// </summary>
    public class EncryptionException : Exception
    {
        public ErrorModel errorModel;

        public EncryptionException(string errorCode, string message) : base(message)
        {
            errorModel = new ErrorModel(errorCode, message, 500);
        }

        public EncryptionException(string message, int statusCode) : base(message)
        {
            errorModel = new ErrorModel(ErrorCodes.GenericException, message, statusCode);
        }

        public EncryptionException(string errorCode, string message, int statusCode) : base(message)
        {
            errorModel = new ErrorModel(errorCode, message, statusCode);
        }

        public EncryptionException(string errorCode, string message, int statusCode, Exception innerException)
            : base(message, innerException)
        {
            errorModel = new ErrorModel(errorCode, message, statusCode);
        }
    }
}
