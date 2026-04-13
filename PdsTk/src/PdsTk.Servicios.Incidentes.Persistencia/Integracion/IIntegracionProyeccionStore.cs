using PdsTk.Contratos.Integracion;

namespace PdsTk.Servicios.Incidentes.Persistencia.Integracion;

public interface IIntegracionProyeccionStore
{
    Task AplicarUsuarioAsync(UsuarioSincronizadoEvento evento, CancellationToken cancellationToken = default);

    Task AplicarPoliticaSlaAsync(PoliticaSlaSincronizadaEvento evento, CancellationToken cancellationToken = default);

    Task GuardarCambiosAsync(CancellationToken cancellationToken = default);
}
