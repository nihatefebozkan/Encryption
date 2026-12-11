namespace Encryption.Domain.Dtos;

/// <summary>Bir yuvadaki seçenek (ör. ① anahtar yuvasında "ML-KEM-768").</summary>
/// <param name="Slot">"keySource" | "cipher" | "signature"</param>
/// <param name="Id">Zarfa yazılan numara.</param>
/// <param name="Key">Enum adı; arayüz çeviri anahtarı olarak kullanır.</param>
/// <param name="Name">Ekranda görünen ad.</param>
/// <param name="Family">Anahtar yuvasında "password" | "keypair"; diğer yuvalarda null.</param>
/// <param name="QuantumSafe">Bu parça bilinen kuantum saldırılarına dayanıklı mı?</param>
/// <param name="Available">İşletim sistemi destekliyor mu?</param>
/// <param name="Ready">Bu projede kullanıma hazır mı? (İmzalar 2. adımda.)</param>
/// <param name="Warning">Zayıf halka uyarısının kodu; yoksa null.</param>
public sealed record RecipeOptionDto(
    string Slot,
    byte Id,
    string Key,
    string Name,
    string? Family,
    bool QuantumSafe,
    bool Available,
    bool Ready,
    string? Warning);
