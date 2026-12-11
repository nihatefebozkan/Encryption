using Encryption.Domain.Dtos;

namespace Encryption.Domain.Interfaces;

/// <summary>Açık/gizli anahtar çifti üretme ve açık anahtarla şifreleme.</summary>
public interface IKeyPairService
{
    Task<KeyPairResponseDto> Generate(KeyPairRequestDto dto);
    Task<EncryptResponseDto> Encrypt(PublicKeyEncryptRequestDto dto);
}
