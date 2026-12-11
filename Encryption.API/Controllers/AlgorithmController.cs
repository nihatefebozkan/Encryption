using Microsoft.AspNetCore.Mvc;
using Encryption.Core.Helpers;
using Encryption.Domain.Interfaces;

namespace Encryption.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AlgorithmController(
        IAlgorithmService algorithmService,
        ILogger<AlgorithmController> logger,
        IHttpContextAccessor httpContextAccessor) : ControllerBase
    {
        [HttpGet("GetAll")]
        public async Task<IActionResult> GetAll()
        {
            return await MethodExecutor.ExecuteAsync(
                async () => Ok(await algorithmService.GetAll()),
                logger, httpContextAccessor, nameof(GetAll));
        }
    }
}
