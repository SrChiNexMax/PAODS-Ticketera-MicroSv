using System.Net.Http.Json;
using PdsTk.Contratos.Integracion;
using PdsTk.Servicios.Incidentes.Persistencia.Integracion;

namespace PdsTk.Servicios.Incidentes.Api.Services;

public class IntegracionEventosSyncRunner(
    IHttpClientFactory httpClientFactory,
    IServiceScopeFactory scopeFactory,
    IntegracionSyncOptions options,
    ILogger<IntegracionEventosSyncRunner> logger) : IIntegracionEventosSyncRunner
{
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly IServiceScopeFactory _scopeFactory = scopeFactory;
    private readonly IntegracionSyncOptions _options = options;
    private readonly ILogger<IntegracionEventosSyncRunner> _logger = logger;

    public async Task SincronizarUnaVezAsync(CancellationToken cancellationToken = default)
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

        var eventos = await response.Content.ReadFromJsonAsync<List<TEvento>>(cancellationToken: cancellationToken);

        if (eventos is null)
        {
            return Array.Empty<TEvento>();
        }

        return eventos;
    }
}
