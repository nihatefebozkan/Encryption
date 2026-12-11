using Microsoft.AspNetCore.Mvc;
using Encryption.Core.Helpers;
using Encryption.Domain.Dtos;
using Encryption.Domain.Interfaces;

namespace Encryption.API.Controllers
{
    // Parola ile şifreleme. Çözme ucu her zarfı kabul eder: yöntem zarfın
    // başlığından okunduğu için açık anahtarlı zarflar da buraya gelir.
    [ApiController]
    [Route("api/[controller]")]
    public class EncryptionController(
        IEncryptionService encryptionService,
        ILogger<EncryptionController> logger,
        IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpPost("Encrypt")]
        public async Task<IActionResult> Encrypt(EncryptRequestDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await encryptionService.Encrypt(dto)),
                logger, httpContextAccessor, nameof(Encrypt));
        }

        [HttpPost("Decrypt")]
        public async Task<IActionResult> Decrypt(DecryptRequestDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await encryptionService.Decrypt(dto)),
                logger, httpContextAccessor, nameof(Decrypt));
        }
    }
}
