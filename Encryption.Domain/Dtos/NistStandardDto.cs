namespace Encryption.Domain.Dtos;

/// <summary>"NIST Standartları" sayfasındaki bir algoritmanın kartı.</summary>
/// <param name="Key">Adres ve istekte kullanılan anahtar, ör. "ml-kem".</param>
/// <param name="Name">Ekranda görünen ad, ör. "ML-KEM-768".</param>
/// <param name="Standard">Yayımlayan belge, ör. "FIPS 203".</param>
/// <param name="IsNist">NIST standardı mı? (Argon2id değil: RFC 9106.)</param>
/// <param name="QuantumSafe">Bilinen kuantum saldırılarına karşı dayanıklı mı?</param>
/// <param name="Available">Bu makinenin işletim sistemi algoritmayı destekliyor mu?</param>
/// <param name="Variants">Seçilebilen parametre kümeleri (yoksa boş).</param>
/// <param name="TamperTargets">Saldırganın bozabileceği parçalar; "none" her zaman ilk sıradadır.</param>
public sealed record NistStandardDto(
    string Key,
    string Name,
    string Standard,
    bool IsNist,
    bool QuantumSafe,
    bool Available,
    IReadOnlyList<string> Variants,
    IReadOnlyList<string> TamperTargets);
