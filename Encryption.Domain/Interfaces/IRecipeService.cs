using Encryption.Domain.Dtos;

namespace Encryption.Domain.Interfaces;

/// <summary>"Kendi Şifreni Kur": yuvalardan seçilen parçalarla şifreleme.</summary>
public interface IRecipeService
{
    Task<List<RecipeOptionDto>> GetOptions();
    Task<RecipeDescribeResponseDto> Describe(RecipeDescribeRequestDto dto);
    Task<KeyPairResponseDto> GenerateSigningKey(RecipeSigningKeyRequestDto dto);
    Task<RecipeEncryptResponseDto> Encrypt(RecipeEncryptRequestDto dto);
    Task<RecipeDecryptResponseDto> Decrypt(RecipeDecryptRequestDto dto);
    Task<RecipeCompareResponseDto> Compare(RecipeCompareRequestDto dto);
}
