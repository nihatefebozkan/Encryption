namespace Encryption.Domain.Dtos;

/// <summary>
/// Şifreleme sonucu. Dışarıya paylaşılacak tek değer <paramref name="Share"/>.
/// <paramref name="Flow"/> yalnızca arayüzün akışı adım adım çizebilmesi içindir.
/// </summary>
public sealed record EncryptResponseDto(string Share, object Flow);
