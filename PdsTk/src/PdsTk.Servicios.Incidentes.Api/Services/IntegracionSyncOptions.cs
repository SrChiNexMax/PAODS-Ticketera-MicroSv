namespace PdsTk.Servicios.Incidentes.Api.Services;

public class IntegracionSyncOptions
{
    public string ApiKey { get; init; } = "PdsTk-Integration-Key-Dev";

    public string AuthEventosBaseUrl { get; init; } = "http://localhost:5031/";

    public string CatalogosEventosBaseUrl { get; init; } = "http://localhost:5033/";

    public int SyncIntervalSeconds { get; init; } = 300;
}
