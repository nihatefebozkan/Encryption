namespace Encryption.Domain.Dtos;

/// <summary>
/// Bir algoritmayı canlı çalıştırma isteği.
/// Anahtarlar her istekte yeniden üretilir ve cevaptan sonra atılır; hiçbiri saklanmaz.
/// </summary>
/// <param name="Algorithm">"ml-kem" | "ml-dsa" | "slh-dsa" | "aes-gcm" | "hmac-sha256" | "argon2id"</param>
/// <param name="Text">İmzalanacak / şifrelenecek metin. Argon2id'de parola.</param>
/// <param name="Tamper">Yolda bozulacak parça; "none" ya da boş = dokunma.</param>
/// <param name="Variant">Parametre kümesi; şimdilik yalnız SLH-DSA'da ("128s" | "128f").</param>
public sealed record NistRunRequestDto(string Algorithm, string? Text, string? Tamper, string? Variant);
