using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PdsTk.Aplicacion.Abstracciones.Persistencia;
using PdsTk.Infraestructura.Persistencia;
using PdsTk.Servicios.Incidentes.Persistencia.Integracion;
using PdsTk.Servicios.Incidentes.Persistencia.Repositorios;

namespace PdsTk.Servicios.Incidentes.Persistencia.Extensions;

public static class IncidentesPersistenciaDependencyInjection
{
    public static IServiceCollection AddIncidentesPersistencia(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("IncidentesDb")
            ?? configuration.GetConnectionString("ConexionSqlServer")
            ?? throw new InvalidOperationException("No se encontro cadena de conexion para IncidentesDb.");

        services.AddDbContext<PdsTkDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IIncidenteRepository, IncidenteRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IPoliticaSlaRepository, PoliticaSlaRepository>();
        services.AddScoped<IComentarioIncidenteRepository, ComentarioIncidenteRepository>();
        services.AddScoped<IRegistroAuditoriaRepository, RegistroAuditoriaRepository>();
        services.AddScoped<IIntegracionProyeccionStore, IntegracionProyeccionStore>();

        return services;
    }
}
