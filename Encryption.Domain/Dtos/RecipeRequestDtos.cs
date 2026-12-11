namespace Encryption.Domain.Dtos;

/// <summary>Tarif: her yuvadan seçilen numara.</summary>
public sealed record RecipeSelectionDto(byte KeySource, byte Cipher, byte Signature = 0);

/// <summary>Tarifi tarif et: zarf düzeni ve güvenlik özeti, şifrelemeden.</summary>
/// <param name="TextBytes">Önizleme için düz metnin bayt sayısı.</param>
public sealed record RecipeDescribeRequestDto(RecipeSelectionDto Recipe, int TextBytes = 0);

/// <summary>
/// Tarifle şifrele. Anahtar yuvası parolaysa <paramref name="Password"/>,
/// açık anahtarsa alıcının <paramref name="PublicKey"/>'i (PEM) gerekir.
/// İmza yuvası doluysa gönderenin gizli imza anahtarı <paramref name="SigningKey"/> (PEM) gerekir.
/// </summary>
public sealed record RecipeEncryptRequestDto(
    RecipeSelectionDto Recipe,
    string Text,
    string? Password = null,
    string? PublicKey = null,
    string? SigningKey = null);

/// <summary>
/// Tarifle çöz. Tarif seçilmez; zarfın içinden okunur.
/// Parola mı gizli anahtar mı gerektiğini zarftaki anahtar yuvası belirler.
/// <paramref name="SenderPublicKey"/> verilirse imzanın tam olarak bu gönderene ait olduğu da kontrol edilir.
/// </summary>
public sealed record RecipeDecryptRequestDto(
    string CipherHex,
    string? Password = null,
    string? PrivateKey = null,
    string? SenderPublicKey = null);

/// <summary>İmza anahtar çifti üretme isteği (gönderen için).</summary>
public sealed record RecipeSigningKeyRequestDto(byte Signature);

/// <summary>Bütün tarifleri aynı metinle ölçme isteği.</summary>
/// <param name="TextBytes">Ölçümde kullanılacak metnin boyu (bayt).</param>
public sealed record RecipeCompareRequestDto(int TextBytes = 1024);
