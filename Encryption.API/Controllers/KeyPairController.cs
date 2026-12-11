using Microsoft.AspNetCore.Mvc;
using Encryption.Core.Helpers;
using Encryption.Domain.Dtos;
using Encryption.Domain.Interfaces;

namespace Encryption.API.Controllers
{
    // Anahtar çifti üretimi ve açık anahtarla şifreleme.
    // Çözme EncryptionController/Decrypt üzerinden yapılır.
    [ApiController]
    [Route("api/[controller]")]
    public class KeyPairController(
        IKeyPairService keyPairService,
        ILogger<KeyPairController> logger,
        IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpPost("Generate")]
        public async Task<IActionResult> Generate(KeyPairRequestDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await keyPairService.Generate(dto)),
                logger, httpContextAccessor, nameof(Generate));
        }

        [HttpPost("Encrypt")]
        public async Task<IActionResult> Encrypt(PublicKeyEncryptRequestDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await keyPairService.Encrypt(dto)),
                logger, httpContextAccessor, nameof(Encrypt));
        }
    }
}
