namespace BrunaMolina.Infrastructure.Identity;

/// <summary>Papéis do ASP.NET Identity usados pela aplicação.</summary>
public static class AppRoles
{
    /// <summary>Acesso ao painel e às métricas.</summary>
    public const string Admin = "Admin";
}

/// <summary>Nomes das políticas de autorização.</summary>
public static class AuthorizationPolicies
{
    /// <summary>Usuário autenticado com o papel <see cref="AppRoles.Admin"/>.</summary>
    public const string Admin = "Admin";
}
