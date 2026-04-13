using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PdsTk.Aplicacion.Abstracciones.Persistencia;
using PdsTk.Aplicacion.Abstracciones.Seguridad;
using PdsTk.Infraestructura.Persistencia;
using PdsTk.Servicios.Auth.Persistencia.Repositorios;
using PdsTk.Servicios.Auth.Persistencia.Seguridad;

namespace PdsTk.Servicios.Auth.Persistencia.Extensions;

public static class AuthPersistenciaDependencyInjection
{
    public static JwtOptions AddAuthPersistencia(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("AuthDb")
            ?? configuration.GetConnectionString("ConexionSqlServer")
            ?? throw new InvalidOperationException("No se encontro cadena de conexion para AuthDb.");

        services.AddDbContext<PdsTkDbContext>(options =>
            options.UseSqlServer(connectionString));

        var jwtOptions = new JwtOptions
        {
            Issuer = configuration["Jwt:Issuer"] ?? "PdsTk.Microservices",
            Audience = configuration["Jwt:Audience"] ?? "PdsTk.Frontend",
            SecretKey = configuration["Jwt:SecretKey"] ?? "PdsTk-Dev-Secret-Key-2026-Change-This-Please",
            ExpiracionMinutos = int.TryParse(configuration["Jwt:ExpiracionMinutos"], out var expiracionMinutos)
                ? expiracionMinutos
                : 120
        };

        services.AddSingleton(jwtOptions);
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddSingleton<ITokenJwtService, JwtTokenService>();

        return jwtOptions;
    }
}
