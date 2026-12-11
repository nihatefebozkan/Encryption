namespace Encryption.Domain.Dtos;

/// <summary>Tarifin özeti: adı ve güvenlik durumu.</summary>
/// <param name="Code">Zarftaki tarif baytları, ör. "030101" (ML-KEM + AES-GCM + ML-DSA).</param>
/// <param name="Name">Ör. "ML-KEM-768 + AES-256-GCM + ML-DSA-65".</param>
/// <param name="Family">Anahtar yuvasının ailesi: "password" | "keypair".</param>
/// <param name="QuantumSafe">Bütün parçalar kuantuma dayanıklı mı?</param>
/// <param name="AuthenticatesSender">Göndereni kanıtlıyor mu? (İmza yuvası doluysa.)</param>
/// <param name="Warnings">Zayıf halka kodları; arayüz kendi dilinde açıklar.</param>
public sealed record RecipeSummaryDto(
    RecipeSelectionDto Recipe,
    string Code,
    string Name,
    string Family,
    bool QuantumSafe,
    bool AuthenticatesSender,
    IReadOnlyList<string> Warnings);

/// <summary>Zarfın bir parçası.</summary>
/// <param name="Key">"header" | "recipe" | "salt" | "capsule" | "wrapped" | "nonce" | "senderKey" | "signature" | "body" | "tag"</param>
/// <param name="Kind">Renk sınıfı: "hdr" | "salt" | "wrap" | "nonce" | "sig" | "body" | "tag"</param>
/// <param name="Bytes">Boyu.</param>
/// <param name="Hex">Gerçek içerik; önizlemede boş.</param>
public sealed record RecipePartDto(string Key, string Kind, int Bytes, string Hex);

/// <summary>İmzanın kontrol sonucu.</summary>
/// <param name="Algorithm">Ör. "ML-DSA-65".</param>
/// <param name="SenderFingerprint">İmzalayan açık anahtarın parmak izi.</param>
/// <param name="SenderMatched">
/// true: beklenen gönderenle aynı · null: beklenen gönderen verilmedi, parmak izini sen karşılaştır.
/// (Eşleşmezse çözme zaten reddedilir.)
/// </param>
public sealed record RecipeSignatureDto(string Algorithm, string SenderFingerprint, bool? SenderMatched);

/// <summary>Önizleme cevabı.</summary>
public sealed record RecipeDescribeResponseDto(RecipeSummaryDto Summary, IReadOnlyList<RecipePartDto> Layout, int EnvelopeBytes);

/// <summary>Şifreleme cevabı. Paylaşılacak tek değer <paramref name="Share"/>.</summary>
public sealed record RecipeEncryptResponseDto(
    string Share,
    RecipeSummaryDto Summary,
    IReadOnlyList<RecipePartDto> Layout,
    int EnvelopeBytes,
    double Ms,
    RecipeSignatureDto? Signature);

/// <summary>Çözme cevabı; tarif zarftan okunmuştur.</summary>
public sealed record RecipeDecryptResponseDto(
    string Text,
    RecipeSummaryDto Summary,
    IReadOnlyList<RecipePartDto> Layout,
    int EnvelopeBytes,
    double Ms,
    RecipeSignatureDto? Signature);

/// <summary>Karşılaştırma tablosunun bir satırı.</summary>
/// <param name="Available">Bu makinede çalıştırılabildi mi? false ise ölçüm yok.</param>
/// <param name="OverheadBytes">Zarfın metne eklediği bayt: zarf boyu − metin boyu.</param>
public sealed record RecipeCompareRowDto(
    RecipeSummaryDto Summary,
    bool Available,
    int EnvelopeBytes,
    int OverheadBytes,
    double EncryptMs,
    double DecryptMs);

/// <summary>Karşılaştırma sonucu.</summary>
public sealed record RecipeCompareResponseDto(int TextBytes, IReadOnlyList<RecipeCompareRowDto> Rows, double TotalMs);
