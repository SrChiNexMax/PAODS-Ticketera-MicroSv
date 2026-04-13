using Microsoft.AspNetCore.Mvc;
using PdsTk.Aplicacion.Abstracciones.Persistencia;
using PdsTk.Contratos.Integracion;

namespace PdsTk.Servicios.Catalogos.Api.Controllers;

[ApiController]
[Route("api/integracion/eventos")]
public class IntegracionEventosController(
    IPoliticaSlaRepository politicaSlaRepository,
    IConfiguration configuration) : ControllerBase
{
    private readonly IPoliticaSlaRepository _politicaSlaRepository = politicaSlaRepository;
    private readonly IConfiguration _configuration = configuration;

    [HttpGet("politicas-sla")]
    public async Task<IActionResult> ObtenerEventosPoliticasSla(CancellationToken cancellationToken)
    {
        if (!Autorizado())
        {
            return Unauthorized(new { mensaje = "No autorizado para integracion." });
        }

        var politicas = await _politicaSlaRepository.ListarActivasAsync(cancellationToken);

        var eventos = politicas
            .OrderBy(x => x.Id)
            .Select(x => new PoliticaSlaSincronizadaEvento(
                DateTime.UtcNow,
                new PoliticaSlaContrato(
                    x.Id,
                    x.Nombre,
                    x.Descripcion,
                    x.Prioridad.ToString(),
                    x.TiempoPrimeraRespuestaMinutos,
                    x.TiempoResolucionMinutos,
                    x.Activo)))
            .ToArray();

        return Ok(eventos);
    }

    private bool Autorizado()
    {
        var configuredKey = _configuration["Integracion:ApiKey"] ?? "PdsTk-Integration-Key-Dev";
        var requestKey = Request.Headers["X-Integration-Key"].FirstOrDefault();
        return string.Equals(configuredKey, requestKey, StringComparison.Ordinal);
    }
}
