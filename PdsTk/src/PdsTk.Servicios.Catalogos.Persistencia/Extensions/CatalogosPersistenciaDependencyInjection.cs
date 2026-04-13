using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PdsTk.Aplicacion.Abstracciones.Persistencia;
using PdsTk.Infraestructura.Persistencia;
using PdsTk.Servicios.Catalogos.Persistencia.Repositorios;

namespace PdsTk.Servicios.Catalogos.Persistencia.Extensions;

public static class CatalogosPersistenciaDependencyInjection
{
    public static IServiceCollection AddCatalogosPersistencia(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("CatalogosDb")
            ?? configuration.GetConnectionString("ConexionSqlServer")
            ?? throw new InvalidOperationException("No se encontro cadena de conexion para CatalogosDb.");

        services.AddDbContext<PdsTkDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IPoliticaSlaRepository, PoliticaSlaRepository>();

        return services;
    }
}
