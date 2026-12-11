namespace Encryption.Domain.Models
{
    /// <summary>
    /// Hata cevabının zarfı. Başarılı istekler düz DTO döner; bu zarf yalnızca
    /// hata yolunda kullanılır.
    /// </summary>
    public class ResponseModel<T>
    {
        public bool Success { get; set; }
        public T? Result { get; set; }
        public ErrorModel? Error { get; set; } = null;
    }
}
