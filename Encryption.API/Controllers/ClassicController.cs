using Microsoft.AspNetCore.Mvc;
using Encryption.Core.Helpers;
using Encryption.Domain.Dtos;
using Encryption.Domain.Interfaces;

namespace Encryption.API.Controllers
{
    // Eğitim: Sezar / Vigenère. Zarf yok; yazı girer, yazı çıkar.
    [ApiController]
    [Route("api/[controller]")]
    public class ClassicController(
        IClassicCipherService classicCipherService,
        ILogger<ClassicController> logger,
        IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpPost("Run")]
        public async Task<IActionResult> Run(ClassicRequestDto dto)
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await classicCipherService.Run(dto)),
                logger, httpContextAccessor, nameof(Run));
        }
    }
}
