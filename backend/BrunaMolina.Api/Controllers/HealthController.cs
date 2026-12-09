using Microsoft.AspNetCore.Mvc;

namespace BrunaMolina.Api.Controllers;

[ApiController]
[Route("api/health")]
public sealed class HealthController : ControllerBase
{
    private readonly string? _version;

    public HealthController(IConfiguration configuration)
    {
        // A Render define RENDER_GIT_COMMIT com o commit em execução. O deploy do GitHub
        // Actions compara este valor para saber quando a versão nova está no ar (antes,
        // a instância antiga respondia 200 e o deploy ficava verde cedo demais).
        var commit = configuration["RENDER_GIT_COMMIT"]?.Trim();
        _version = string.IsNullOrEmpty(commit) ? null : commit[..Math.Min(12, commit.Length)];
    }

    [HttpGet]
    public IActionResult Get() => Ok(new
    {
        status = "ok",
        service = "BrunaMolina.Api",
        version = _version,
        timestamp = DateTime.UtcNow,
    });
}
