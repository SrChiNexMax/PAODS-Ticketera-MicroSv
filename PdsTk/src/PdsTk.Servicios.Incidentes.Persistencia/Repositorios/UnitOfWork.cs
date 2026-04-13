using PdsTk.Aplicacion.Abstracciones.Persistencia;
using PdsTk.Infraestructura.Persistencia;

namespace PdsTk.Servicios.Incidentes.Persistencia.Repositorios;

public class UnitOfWork(PdsTkDbContext context) : IUnitOfWork
{
    private readonly PdsTkDbContext _context = context;

    public Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}

