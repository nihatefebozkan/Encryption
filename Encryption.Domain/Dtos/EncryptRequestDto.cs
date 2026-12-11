using Encryption.Domain.Enums;

namespace Encryption.Domain.Dtos;

/// <summary>Parola ile şifreleme isteği.</summary>
public sealed record EncryptRequestDto(string Password, string Text, byte Algorithm = (byte)CipherAlgorithm.MyFeistel);
