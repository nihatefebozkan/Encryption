namespace Encryption.Domain.Dtos;

/// <summary>
/// Üretilen anahtar çifti ve ekranda gösterilecek kısa bilgi.
/// Gizli anahtar sunucuda saklanmaz; yalnızca bu cevapta döner.
/// </summary>
public sealed record KeyPairResponseDto(
    string PublicKey,
    string PrivateKey,
    string Label,
    string Fingerprint,
    double Ms);
