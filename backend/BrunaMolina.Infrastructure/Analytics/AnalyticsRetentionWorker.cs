using BrunaMolina.Application;
using BrunaMolina.Application.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace BrunaMolina.Infrastructure.Analytics;

/// <summary>
/// Apaga, uma vez por dia, eventos mais antigos que Analytics:RetentionDays
/// (minimização de dados: o painel não precisa de histórico ilimitado).
/// </summary>
public sealed class AnalyticsRetentionWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly AnalyticsOptions _options;
    private readonly TimeProvider _time;
    private readonly ILogger<AnalyticsRetentionWorker> _logger;

    public AnalyticsRetentionWorker(
        IServiceScopeFactory scopes,
        AnalyticsOptions options,
        TimeProvider time,
        ILogger<AnalyticsRetentionWorker> logger)
    {
        _scopes = scopes;
        _options = options;
        _time = time;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (_options.RetentionDays <= 0)
        {
            return;
        }

        try
        {
            // Não disputa recursos com a inicialização (migrações, primeiro acesso).
            await Task.Delay(TimeSpan.FromMinutes(1), _time, stoppingToken);
            using var timer = new PeriodicTimer(TimeSpan.FromHours(24), _time);
            do
            {
                await RunOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Encerramento normal.
        }
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = _scopes.CreateAsyncScope();
            var analytics = scope.ServiceProvider.GetRequiredService<IAnalyticsService>();
            var removed = await analytics.ApplyRetentionAsync(stoppingToken);
            if (removed > 0)
            {
                _logger.LogInformation("Retenção: {Count} eventos antigos removidos.", removed);
            }
        }
        // Qualquer falha que não seja o encerramento do app (inclusive um timeout, que
        // também chega como OperationCanceledException) só é registrada: uma exceção que
        // escapasse daqui derrubaria a API inteira (comportamento padrão do .NET 8).
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Falha na limpeza de eventos antigos; nova tentativa em 24 h.");
        }
    }
}
