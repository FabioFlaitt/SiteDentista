using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace BrunaMolina.Infrastructure.Identity;

/// <summary>
/// Garante o papel "Admin" e, se AdminSeed:Enabled=true, cria (ou promove) o usuário
/// administrador a partir de variáveis de ambiente. Nenhuma credencial vive no código.
/// Os logs não registram e-mail nem senha.
/// </summary>
public static class AdminSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        if (!await roles.RoleExistsAsync(AppRoles.Admin))
        {
            await roles.CreateAsync(new IdentityRole<Guid>(AppRoles.Admin));
        }

        if (!config.GetValue("AdminSeed:Enabled", false))
        {
            return;
        }

        var email = config["AdminSeed:Email"];
        var password = config["AdminSeed:Password"];
        var displayName = config["AdminSeed:DisplayName"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("AdminSeed habilitado, mas e-mail ou senha não foram informados; nada foi criado.");
            return;
        }

        var users = services.GetRequiredService<UserManager<AdminUser>>();
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new AdminUser
            {
                Email = email,
                UserName = email,
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? "Administração" : displayName,
                EmailConfirmed = true,
            };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                var errors = string.Join("; ", created.Errors.Select(e => e.Code));
                throw new InvalidOperationException($"Admin seed failed: {errors}");
            }
            logger.LogInformation("Usuário administrador criado pelo AdminSeed. Desligue AdminSeed:Enabled.");
        }
        else
        {
            // O usuário já existe: a senha inicial na configuração só serve de risco (quem
            // lê as variáveis de ambiente ganha a senha, se ela não foi trocada).
            logger.LogWarning(
                "AdminSeed:Enabled continua ligado, mas o administrador já existe. Desligue-o e " +
                "apague AdminSeed:Password das variáveis de ambiente.");
        }

        if (!await users.IsInRoleAsync(user, AppRoles.Admin))
        {
            await users.AddToRoleAsync(user, AppRoles.Admin);
            logger.LogInformation("Papel Admin atribuído ao usuário do AdminSeed.");
        }
    }
}
