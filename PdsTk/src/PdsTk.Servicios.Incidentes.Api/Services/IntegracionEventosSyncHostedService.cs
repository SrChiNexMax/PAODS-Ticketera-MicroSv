namespace PdsTk.Servicios.Incidentes.Api.Services;

public class IntegracionEventosSyncHostedService(
    IntegracionSyncOptions options,
    IIntegracionEventosSyncRunner runner,
    ILogger<IntegracionEventosSyncHostedService> logger) : BackgroundService
{
    private readonly IntegracionSyncOptions _options = options;
    private readonly IIntegracionEventosSyncRunner _runner = runner;
    private readonly ILogger<IntegracionEventosSyncHostedService> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await _runner.SincronizarUnaVezAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "No se pudo completar la sincronizacion de eventos de integracion.");
            }

            await Task.Delay(TimeSpan.FromSeconds(_options.SyncIntervalSeconds), stoppingToken);
        }
    }
}
