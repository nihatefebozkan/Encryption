namespace Encryption.Domain.Dtos;

/// <summary>Açık anahtarla şifreleme isteği.</summary>
public sealed record PublicKeyEncryptRequestDto(byte Algorithm, string PublicKey, string Text);
