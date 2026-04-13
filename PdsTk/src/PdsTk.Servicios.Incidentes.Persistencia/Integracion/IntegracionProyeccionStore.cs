using Microsoft.EntityFrameworkCore;
using PdsTk.Contratos.Integracion;
using PdsTk.Dominio.Entidades;
using PdsTk.Dominio.Enumeradores;
using PdsTk.Infraestructura.Persistencia;

namespace PdsTk.Servicios.Incidentes.Persistencia.Integracion;

public class IntegracionProyeccionStore(PdsTkDbContext context) : IIntegracionProyeccionStore
{
    private readonly PdsTkDbContext _context = context;

    public async Task AplicarUsuarioAsync(UsuarioSincronizadoEvento evento, CancellationToken cancellationToken = default)
    {
        var rol = await _context.Roles
            .FirstOrDefaultAsync(x => x.Nombre == evento.Usuario.Rol, cancellationToken);

        if (rol is null)
        {
            rol = new Rol
            {
                Nombre = evento.Usuario.Rol,
                Descripcion = $"Rol sincronizado desde Auth: {evento.Usuario.Rol}",
                Activo = true,
                FechaCreacion = DateTime.UtcNow
            };

            await _context.Roles.AddAsync(rol, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);
        }

        var usuario = await _context.Usuarios
            .FirstOrDefaultAsync(x => x.Id == evento.Usuario.Id, cancellationToken);

        usuario ??= await _context.Usuarios
            .FirstOrDefaultAsync(x => x.Correo == evento.Usuario.Correo, cancellationToken);

        if (usuario is null)
        {
            usuario = new Usuario
            {
                Nombre = evento.Usuario.Nombre,
                Correo = evento.Usuario.Correo,
                Clave = "SYNC_NO_PASSWORD",
                Activo = evento.Usuario.Activo,
                FechaCreacion = DateTime.UtcNow,
                RolId = rol.Id
            };

            await _context.Usuarios.AddAsync(usuario, cancellationToken);
            return;
        }

        usuario.Nombre = evento.Usuario.Nombre;
        usuario.Correo = evento.Usuario.Correo;
        usuario.Activo = evento.Usuario.Activo;
        usuario.RolId = rol.Id;
    }

    public async Task AplicarPoliticaSlaAsync(PoliticaSlaSincronizadaEvento evento, CancellationToken cancellationToken = default)
    {
        var prioridad = Enum.TryParse<PrioridadIncidente>(evento.Politica.Prioridad, out var prioridadParseada)
            ? prioridadParseada
            : PrioridadIncidente.Media;

        var politica = await _context.PoliticasSLA
            .FirstOrDefaultAsync(x => x.Id == evento.Politica.Id, cancellationToken);

        politica ??= await _context.PoliticasSLA
            .FirstOrDefaultAsync(x => x.Prioridad == prioridad, cancellationToken);

        if (politica is null)
        {
            politica = new PoliticaSLA
            {
                Nombre = evento.Politica.Nombre,
                Descripcion = evento.Politica.Descripcion,
                Prioridad = prioridad,
                TiempoPrimeraRespuestaMinutos = evento.Politica.TiempoPrimeraRespuestaMinutos,
                TiempoResolucionMinutos = evento.Politica.TiempoResolucionMinutos,
                Activo = evento.Politica.Activo,
                FechaCreacion = DateTime.UtcNow
            };

            await _context.PoliticasSLA.AddAsync(politica, cancellationToken);
            return;
        }

        politica.Nombre = evento.Politica.Nombre;
        politica.Descripcion = evento.Politica.Descripcion;
        politica.Prioridad = prioridad;
        politica.TiempoPrimeraRespuestaMinutos = evento.Politica.TiempoPrimeraRespuestaMinutos;
        politica.TiempoResolucionMinutos = evento.Politica.TiempoResolucionMinutos;
        politica.Activo = evento.Politica.Activo;
    }

    public Task GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        return _context.SaveChangesAsync(cancellationToken);
    }
}
