namespace Encryption.Domain.Dtos;

/// <summary>Açık/gizli anahtar çifti üretme isteği.</summary>
public sealed record KeyPairRequestDto(byte Algorithm);
