namespace BrunaMolina.Application;

/// <summary>Configuração da coleta própria de acessos (seção "Analytics").</summary>
public sealed class AnalyticsOptions
{
    public const string SectionName = "Analytics";

    /// <summary>Deslocamento usado para agrupar os dias. Padrão: -3 (horário de Brasília).</summary>
    public int UtcOffsetHours { get; set; } = -3;

    /// <summary>
    /// Por quantos dias os eventos brutos são mantidos (padrão ~13 meses). 0 desliga a
    /// limpeza automática.
    /// </summary>
    public int RetentionDays { get; set; } = 395;

    /// <summary>
    /// Domínios do próprio site: uma "origem" igual a um deles não conta como
    /// referência externa. Quando vazio, é derivado de Cors:AllowedOrigins.
    /// </summary>
    public string[] SiteHosts { get; set; } = Array.Empty<string>();
}
