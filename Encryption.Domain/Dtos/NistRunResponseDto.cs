namespace Encryption.Domain.Dtos;

/// <summary>
/// Canlı çalıştırmanın sonucu. Her gösterim aynı biçimi kullanır:
/// gönderen üretir → (isteğe bağlı) saldırgan bozar → alıcı doğrular.
/// </summary>
/// <param name="Algorithm">İstekteki anahtar, ör. "ml-dsa".</param>
/// <param name="Parameters">Kullanılan parametre kümesi, ör. "ML-DSA-65".</param>
/// <param name="Verified">Alıcı tarafındaki doğrulama geçti mi?</param>
/// <param name="Tampered">Bozulan parça; dokunulmadıysa "none".</param>
/// <param name="Values">Ekranda gösterilecek değerler (sırasıyla).</param>
/// <param name="Sizes">Boyutlar, bayt cinsinden.</param>
/// <param name="Timings">Süreler, milisaniye cinsinden.</param>
public sealed record NistRunResponseDto(
    string Algorithm,
    string Parameters,
    bool Verified,
    string Tampered,
    IReadOnlyList<NistValueDto> Values,
    IReadOnlyList<NistMeasureDto> Sizes,
    IReadOnlyList<NistMeasureDto> Timings);

/// <summary>Gösterilecek bir değer. Arayüz <c>Key</c>'i kendi dil dosyasında çevirir.</summary>
/// <param name="Key">Çeviri anahtarı, ör. "signature".</param>
/// <param name="Value">Değerin kendisi.</param>
/// <param name="Kind">"hex" | "text" | "fingerprint" | "bool"</param>
public sealed record NistValueDto(string Key, string Value, string Kind);

/// <summary>Bir ölçüm: boyut (bayt) ya da süre (ms).</summary>
public sealed record NistMeasureDto(string Key, double Value);
