using System.Net.Http.Json;
using PdsTk.Contratos.Integracion;
using PdsTk.Servicios.Incidentes.Persistencia.Integracion;

namespace PdsTk.Servicios.Incidentes.Api.Services;

public class IntegracionEventosSyncHostedService(
    IHttpClientFactory httpClientFactory,
    IServiceScopeFactory scopeFactory,
    IntegracionSyncOptions options,
    ILogger<IntegracionEventosSyncHostedService> logger) : BackgroundService
{
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly IntegracionSyncOptions _options = options;
    private readonly ILogger<IntegracionEventosSyncHostedService> _logger = logger;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SincronizarAsync(stoppingToken);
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

    private async Task SincronizarAsync(CancellationToken cancellationToken)
    {
        var eventosUsuarios = await ObtenerEventosAsync<UsuarioSincronizadoEvento>(
            "integracion-auth",
            "api/integracion/eventos/usuarios",
            cancellationToken);

        var eventosPoliticas = await ObtenerEventosAsync<PoliticaSlaSincronizadaEvento>(
            "integracion-catalogos",
            "api/integracion/eventos/politicas-sla",
            cancellationToken);

        if (eventosUsuarios.Count == 0 && eventosPoliticas.Count == 0)
        {
            _logger.LogInformation("Sincronizacion de integracion completada sin cambios.");
            return;
        }

        using var scope = _scopeFactory.CreateScope();
        var store = scope.ServiceProvider.GetRequiredService<IIntegracionProyeccionStore>();

        foreach (var evento in eventosUsuarios)
        {
            await store.AplicarUsuarioAsync(evento, cancellationToken);
        }

        foreach (var evento in eventosPoliticas)
        {
            await store.AplicarPoliticaSlaAsync(evento, cancellationToken);
        }

        await store.GuardarCambiosAsync(cancellationToken);

        _logger.LogInformation(
            "Sincronizacion de integracion aplicada. Usuarios: {Usuarios}, PoliticasSla: {PoliticasSla}",
            eventosUsuarios.Count,
            eventosPoliticas.Count);
    }

    private async Task<IReadOnlyCollection<TEvento>> ObtenerEventosAsync<TEvento>(
        string clienteNombre,
        string path,
        CancellationToken cancellationToken)
    {
        var client = _httpClientFactory.CreateClient(clienteNombre);

        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("X-Integration-Key", _options.ApiKey);

        using var response = await client.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning(
                "No se pudieron obtener eventos de {Cliente}. Status: {StatusCode}",
                clienteNombre,
                (int)response.StatusCode);
            return Array.Empty<TEvento>();
        }

        var eventos = await response.Content.ReadFromJsonAsync<IReadOnlyCollection<TEvento>>(cancellationToken: cancellationToken);
        return eventos ?? Array.Empty<TEvento>();
    }
}
