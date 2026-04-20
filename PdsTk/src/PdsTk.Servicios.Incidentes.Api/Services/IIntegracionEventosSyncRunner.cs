namespace PdsTk.Servicios.Incidentes.Api.Services;

public interface IIntegracionEventosSyncRunner
{
    Task SincronizarUnaVezAsync(CancellationToken cancellationToken = default);
}
