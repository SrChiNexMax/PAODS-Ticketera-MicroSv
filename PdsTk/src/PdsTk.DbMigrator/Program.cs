using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using PdsTk.Infraestructura.Persistencia;
using PdsTk.Infraestructura.Persistencia.Inicializadores;

var builder = Host.CreateApplicationBuilder(args);
var configuration = builder.Configuration;

var objetivos = new (string Nombre, string? ConnectionString)[]
{
    ("AuthDb", configuration.GetConnectionString("AuthDb")),
    ("IncidentesDb", configuration.GetConnectionString("IncidentesDb")),
    ("CatalogosDb", configuration.GetConnectionString("CatalogosDb"))
};

foreach (var objetivo in objetivos)
{
    if (string.IsNullOrWhiteSpace(objetivo.ConnectionString))
    {
        Console.WriteLine($"[DbMigrator] Se omite {objetivo.Nombre}: sin cadena de conexion.");
        continue;
    }

    Console.WriteLine($"[DbMigrator] Aplicando migraciones y semilla para {objetivo.Nombre}...");

    var options = new DbContextOptionsBuilder<PdsTkDbContext>()
        .UseSqlServer(objetivo.ConnectionString)
        .Options;

    await using var dbContext = new PdsTkDbContext(options);
    await DbInicializador.InicializarAsync(dbContext);

    Console.WriteLine($"[DbMigrator] {objetivo.Nombre} completado.");
}

Console.WriteLine("[DbMigrator] Proceso completado correctamente.");
