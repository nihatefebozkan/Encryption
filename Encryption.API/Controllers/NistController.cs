using Microsoft.AspNetCore.Mvc;
using Encryption.Core.Helpers;
using Encryption.Domain.Dtos;
using Encryption.Domain.Interfaces;

namespace Encryption.API.Controllers
{
    // "NIST Standartları" modülü: ML-KEM, ML-DSA, SLH-DSA, AES-GCM, HMAC ve
    // (karşılaştırma için) Argon2id. Hiçbir anahtar saklanmaz.
    [ApiController]
    [Route("api/[controller]")]
    public class NistController(
        INistService nistService,
        ILogger<NistController> logger,
        IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll()
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await nistService.GetAll()),
                logger, httpContextAccessor, nameof(GetAll));
        }

        [HttpPost("Run")]
        public async Task<IActionResult> Run(NistRunRequestDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await nistService.Run(dto)),
                logger, httpContextAccessor, nameof(Run));
        }
    }
}
