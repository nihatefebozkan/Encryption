using Encryption.Domain.Dtos;

namespace Encryption.Domain.Interfaces;

/// <summary>
/// Parola ile şifreleme ve zarf çözme. Çözerken yöntem zarfın başlığından
/// okunur; parola mı gizli anahtar mı gerektiğini yöntem belirler.
/// </summary>
public interface IEncryptionService
{
    Task<EncryptResponseDto> Encrypt(EncryptRequestDto dto);
    Task<DecryptResponseDto> Decrypt(DecryptRequestDto dto);
}
