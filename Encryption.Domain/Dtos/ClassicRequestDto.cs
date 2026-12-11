namespace Encryption.Domain.Dtos;

/// <summary>
/// Eğitim amaçlı tarihî şifre isteği (Sezar, Vigenère).
/// Zarf yoktur: yazı girer, yazı çıkar.
/// </summary>
public sealed record ClassicRequestDto(byte Algorithm, string Key, string Text, bool Decrypt = false);
