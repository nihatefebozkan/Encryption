namespace Encryption.Domain.Models
{
    /// <summary>
    /// Hatanın makine tarafından okunabilir tanımı. Arayüz <see cref="ErrorCode"/>
    /// değerini kendi dil dosyasındaki metinle eşleştirir; <see cref="Message"/>
    /// geliştirici ve günlük içindir.
    /// </summary>
    public class ErrorModel
    {
        public string ErrorCode { get; set; } = string.Empty;
        public int StatusCode { get; set; }
        public string? Description { get; set; }
        public string Message { get; set; } = string.Empty;
        public string CorrelationId { get; set; } = Guid.NewGuid().ToString();
        public DateTime TimeStamp { get; set; }

        public ErrorModel()
        {
        }

        public ErrorModel(string errorCode, string message)
        {
            ErrorCode = errorCode;
            Message = message;
            StatusCode = 500;
            CorrelationId = Guid.NewGuid().ToString();
            TimeStamp = DateTime.UtcNow;
        }

        public ErrorModel(string errorCode, string message, int statusCode)
        {
            ErrorCode = errorCode;
            Message = message;
            StatusCode = statusCode;
            CorrelationId = Guid.NewGuid().ToString();
            TimeStamp = DateTime.UtcNow;
        }

        public ErrorModel(string errorCode, string description, string message, int statusCode)
        {
            ErrorCode = errorCode;
            Description = description;
            Message = message;
            StatusCode = statusCode;
            CorrelationId = Guid.NewGuid().ToString();
            TimeStamp = DateTime.UtcNow;
        }
    }
}
