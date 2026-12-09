using BrunaMolina.Api.Configuration;
using BrunaMolina.Api.Security;
using BrunaMolina.Application.DTOs;
using BrunaMolina.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace BrunaMolina.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController : ControllerBase
{
    // Mesma resposta para e-mail inexistente, senha errada e conta bloqueada:
    // não revela quais e-mails têm conta.
    private const string InvalidCredentials =
        "E-mail ou senha inválidos, ou acesso temporariamente bloqueado após várias tentativas.";

    // Hash de uma senha aleatória, para gastar o mesmo tempo de verificação quando o
    // e-mail não existe (evita descobrir contas medindo o tempo de resposta).
    private static readonly Lazy<string> DummyPasswordHash = new(() =>
        new PasswordHasher<AdminUser>().HashPassword(new AdminUser(), Guid.NewGuid().ToString("N")));

    private readonly UserManager<AdminUser> _userManager;
    private readonly SignInManager<AdminUser> _signInManager;
    private readonly LoginFailureTracker _failures;

    public AuthController(
        UserManager<AdminUser> userManager,
        SignInManager<AdminUser> signInManager,
        LoginFailureTracker failures)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _failures = failures;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [RequestSizeLimit(4096)]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password)
            || request.Email.Length > 256 || request.Password.Length > 256)
        {
            return BadRequest(new { message = "Informe e-mail e senha." });
        }

        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null)
        {
            _userManager.PasswordHasher.VerifyHashedPassword(new AdminUser(), DummyPasswordHash.Value, request.Password);
            return Unauthorized(new { message = InvalidCredentials });
        }

        // Bloqueio por (conta, IP): quem erra a senha bloqueia só o próprio IP, não a
        // conta inteira (ver LoginFailureTracker).
        var clientIp = ClientRequestInfo.GetClientIp(HttpContext);
        if (_failures.IsBlocked(user.Id, clientIp))
        {
            return Unauthorized(new { message = InvalidCredentials });
        }

        // Cookie do próprio Identity (Identity.Application): inclui o security stamp e
        // os papéis, e é o mesmo esquema que a autenticação lê nas próximas requisições.
        // lockoutOnFailure: false — o bloqueio da conta inteira (Identity) permitiria que
        // qualquer pessoa trancasse a administradora; um bloqueio manual no banco
        // (LockoutEnd) continua valendo.
        var result = await _signInManager.PasswordSignInAsync(
            user, request.Password, isPersistent: false, lockoutOnFailure: false);
        if (!result.Succeeded)
        {
            if (!result.IsLockedOut)
            {
                _failures.RecordFailure(user.Id, clientIp);
            }
            return Unauthorized(new { message = InvalidCredentials });
        }

        _failures.Reset(user.Id, clientIp);
        user.LastLoginAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        return Ok(new LoginResponse(await ToResponseAsync(user)));
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<AdminUserResponse>> Me()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }
        return Ok(await ToResponseAsync(user));
    }

    [HttpPost("change-password")]
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    [RequestSizeLimit(4096)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (string.IsNullOrEmpty(request.CurrentPassword) || string.IsNullOrEmpty(request.NewPassword)
            || request.NewPassword.Length > 256)
        {
            return BadRequest(new { message = "Informe a senha atual e a nova senha." });
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized();
        }

        var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = "Não foi possível alterar a senha.",
                errors = result.Errors.Select(e => e.Description).ToArray(),
            });
        }

        // A troca renova o security stamp: outras sessões abertas caem na próxima
        // validação; esta recebe um cookie novo.
        await _signInManager.RefreshSignInAsync(user);
        return NoContent();
    }

    private async Task<AdminUserResponse> ToResponseAsync(AdminUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);
        return new AdminUserResponse(user.Id, user.Email ?? string.Empty, user.DisplayName, roles.ToArray());
    }
}
