using Microsoft.AspNetCore.Mvc;
using Encryption.Core.Helpers;
using Encryption.Domain.Dtos;
using Encryption.Domain.Interfaces;

namespace Encryption.API.Controllers
{
    // "Kendi Şifreni Kur": yuvalardan seçilen parçalarla şifreleme (yöntem 9).
    // Options  → yuvalar ve seçenekleri
    // Describe → zarf düzeni ve güvenlik özeti (şifrelemeden)
    // SigningKey → gönderen için imza anahtar çifti (ML-DSA / SLH-DSA)
    // Encrypt / Decrypt → tarif zarfın içine yazılır; çözerken seçilmez.
    // Compare  → bütün tarifleri aynı metinle ölçer
    [ApiController]
    [Route("api/[controller]")]
    public class RecipeController(
        IRecipeService recipeService,
        ILogger<RecipeController> logger,
        IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpGet("Options")]
        public async Task<IActionResult> Options()
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await recipeService.GetOptions()),
                logger, httpContextAccessor, nameof(Options));
        }

        [HttpPost("Describe")]
        public async Task<IActionResult> Describe(RecipeDescribeRequestDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await recipeService.Describe(dto)),
                logger, httpContextAccessor, nameof(Describe));
        }

        [HttpPost("SigningKey")]
        public async Task<IActionResult> SigningKey(RecipeSigningKeyRequestDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await recipeService.GenerateSigningKey(dto)),
                logger, httpContextAccessor, nameof(SigningKey));
        }

        [HttpPost("Encrypt")]
        public async Task<IActionResult> Encrypt(RecipeEncryptRequestDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await recipeService.Encrypt(dto)),
                logger, httpContextAccessor, nameof(Encrypt));
        }

        [HttpPost("Decrypt")]
        public async Task<IActionResult> Decrypt(RecipeDecryptRequestDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await recipeService.Decrypt(dto)),
                logger, httpContextAccessor, nameof(Decrypt));
        }

        [HttpPost("Compare")]
        public async Task<IActionResult> Compare(RecipeCompareRequestDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await recipeService.Compare(dto)),
                logger, httpContextAccessor, nameof(Compare));
        }
    }
}
