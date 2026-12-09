namespace BrunaMolina.Application.Validation;

/// <summary>
/// Erro de validação de um evento público. Só a mensagem desta exceção é devolvida ao
/// cliente (HTTP 400); qualquer outra exceção vira um 500 genérico, para que detalhes
/// internos (de framework ou banco) nunca vazem na resposta.
/// </summary>
public sealed class AnalyticsValidationException : Exception
{
    public AnalyticsValidationException(string message) : base(message) { }

    public AnalyticsValidationException() { }

    public AnalyticsValidationException(string message, Exception innerException)
        : base(message, innerException) { }
}
