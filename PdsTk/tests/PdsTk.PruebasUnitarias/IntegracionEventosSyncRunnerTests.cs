using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using PdsTk.Contratos.Integracion;
using PdsTk.Dominio.Enumeradores;
using PdsTk.Infraestructura.Persistencia;
using PdsTk.Servicios.Incidentes.Api.Services;
using PdsTk.Servicios.Incidentes.Persistencia.Integracion;

namespace PdsTk.PruebasUnitarias;

public class IntegracionEventosSyncRunnerTests
{
    [Fact]
    public async Task SincronizarUnaVezAsync_AplicaEventosDeUsuariosYPoliticas()
    {
        var authHeaderValidado = false;
        var catalogosHeaderValidado = false;

        var eventosUsuarios = new[]
        {
            new UsuarioSincronizadoEvento(
                DateTime.UtcNow,
                new UsuarioContrato(101, "Usuario Integracion", "integracion@pdstk.com", "Agente", true))
        };

        var eventosPoliticas = new[]
        {
            new PoliticaSlaSincronizadaEvento(
                DateTime.UtcNow,
                new PoliticaSlaContrato(501, "SLA Integracion", "Politica sincronizada", "Alta", 30, 120, true))
        };

        var provider = ConstruirProvider(
            apiKey: "Integration-Test-Key",
            authResponder: CrearResponderJson(eventosUsuarios, request =>
            {
                authHeaderValidado = request.Headers.TryGetValues("X-Integration-Key", out var values)
                    && values.Contains("Integration-Test-Key");
            }),
            catalogosResponder: CrearResponderJson(eventosPoliticas, request =>
            {
                catalogosHeaderValidado = request.Headers.TryGetValues("X-Integration-Key", out var values)
                    && values.Contains("Integration-Test-Key");
            }));

        var runner = provider.GetRequiredService<IIntegracionEventosSyncRunner>();
        await runner.SincronizarUnaVezAsync();

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PdsTkDbContext>();
        var usuariosPersistidos = await context.Usuarios
            .Select(x => new { x.Id, x.Correo, x.Nombre, x.RolId, x.Activo })
            .ToListAsync();
        var politicasPersistidas = await context.PoliticasSLA
            .Select(x => new { x.Id, x.Nombre, x.Prioridad })
            .ToListAsync();

        var usuario = await context.Usuarios.Include(x => x.Rol)
            .FirstOrDefaultAsync(x => x.Correo == "integracion@pdstk.com");
        var politica = await context.PoliticasSLA
            .FirstOrDefaultAsync(x => x.Nombre == "SLA Integracion");

        Assert.True(authHeaderValidado);
        Assert.True(catalogosHeaderValidado);
        Assert.True(
            politicasPersistidas.Count > 0,
            $"No se persistio ninguna politica SLA desde la sincronizacion. Politicas: {JsonSerializer.Serialize(politicasPersistidas)}");
        Assert.True(
            usuariosPersistidos.Count > 0,
            $"No se persistio ningun usuario desde la sincronizacion. Usuarios: {JsonSerializer.Serialize(usuariosPersistidos)}");
        Assert.NotNull(usuario);
        Assert.Equal("Agente", usuario!.Rol?.Nombre);
        Assert.True(usuario.Activo);
        Assert.NotNull(politica);
        Assert.Equal(PrioridadIncidente.Alta, politica!.Prioridad);
        Assert.Equal(30, politica.TiempoPrimeraRespuestaMinutos);
        Assert.Equal(120, politica.TiempoResolucionMinutos);
    }

    [Fact]
    public async Task DeserializacionEventos_DesdeJsonYHttpContent_Funciona()
    {
        var eventosUsuarios = new[]
        {
            new UsuarioSincronizadoEvento(
                DateTime.UtcNow,
                new UsuarioContrato(101, "Usuario Integracion", "integracion@pdstk.com", "Agente", true))
        };

        var json = JsonSerializer.Serialize(eventosUsuarios);

        var desdeJson = JsonSerializer.Deserialize<List<UsuarioSincronizadoEvento>>(json);
        Assert.NotNull(desdeJson);
        Assert.Single(desdeJson!);

        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        var desdeHttp = await content.ReadFromJsonAsync<List<UsuarioSincronizadoEvento>>();
        Assert.NotNull(desdeHttp);
        Assert.Single(desdeHttp!);
    }

    [Fact]
    public async Task SincronizarUnaVezAsync_NoAplicaCambiosCuandoIntegracionNoAutoriza()
    {
        var provider = ConstruirProvider(
            apiKey: "Integration-Test-Key",
            authResponder: _ => new HttpResponseMessage(HttpStatusCode.Unauthorized),
            catalogosResponder: _ => new HttpResponseMessage(HttpStatusCode.Unauthorized));

        var runner = provider.GetRequiredService<IIntegracionEventosSyncRunner>();
        await runner.SincronizarUnaVezAsync();

        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PdsTkDbContext>();

        Assert.Empty(await context.Usuarios.ToListAsync());
        Assert.Empty(await context.PoliticasSLA.ToListAsync());
    }

    private static ServiceProvider ConstruirProvider(
        string apiKey,
        Func<HttpRequestMessage, HttpResponseMessage> authResponder,
        Func<HttpRequestMessage, HttpResponseMessage> catalogosResponder)
    {
        var services = new ServiceCollection();
        var databaseRoot = new InMemoryDatabaseRoot();
        var databaseName = $"tests-integracion-{Guid.NewGuid():N}";

        services.AddLogging();
        services.AddDbContext<PdsTkDbContext>(options =>
            options.UseInMemoryDatabase(databaseName, databaseRoot));
        services.AddScoped<IIntegracionProyeccionStore, IntegracionProyeccionStore>();

        var options = new IntegracionSyncOptions
        {
            ApiKey = apiKey,
            AuthEventosBaseUrl = "http://auth.test/",
            CatalogosEventosBaseUrl = "http://catalogos.test/",
            SyncIntervalSeconds = 999
        };

        services.AddSingleton(options);
        services.AddSingleton<IHttpClientFactory>(
            new HttpClientFactoryFalso(new Dictionary<string, HttpClient>
            {
                ["integracion-auth"] = new HttpClient(new HttpMessageHandlerFalso(authResponder))
                {
                    BaseAddress = new Uri(options.AuthEventosBaseUrl)
                },
                ["integracion-catalogos"] = new HttpClient(new HttpMessageHandlerFalso(catalogosResponder))
                {
                    BaseAddress = new Uri(options.CatalogosEventosBaseUrl)
                }
            }));

        services.AddSingleton<IIntegracionEventosSyncRunner, IntegracionEventosSyncRunner>();

        return services.BuildServiceProvider();
    }

    private static Func<HttpRequestMessage, HttpResponseMessage> CrearResponderJson<T>(
        T payload,
        Action<HttpRequestMessage>? validarRequest = null)
    {
        var json = JsonSerializer.Serialize(payload);

        return request =>
        {
            validarRequest?.Invoke(request);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
        };
    }

    private sealed class HttpClientFactoryFalso(Dictionary<string, HttpClient> clients) : IHttpClientFactory
    {
        private readonly Dictionary<string, HttpClient> _clients = clients;

        public HttpClient CreateClient(string name) => _clients[name];
    }

    private sealed class HttpMessageHandlerFalso(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder = responder;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = _responder(request);

            if (response.Content is null && response.StatusCode == HttpStatusCode.OK)
            {
                response.Content = new StringContent("[]", Encoding.UTF8, "application/json");
            }

            return Task.FromResult(response);
        }
    }
}

