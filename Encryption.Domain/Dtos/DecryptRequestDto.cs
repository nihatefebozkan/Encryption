namespace Encryption.Domain.Dtos;

/// <summary>
/// Çözme isteği. Yöntem seçilmez; zarfın başlığından otomatik anlaşılır.
/// Parola mı gizli anahtar mı gerektiğini yöntemin kendisi belirler.
/// </summary>
public sealed record DecryptRequestDto(string CipherHex, string? Password = null, string? PrivateKey = null);
