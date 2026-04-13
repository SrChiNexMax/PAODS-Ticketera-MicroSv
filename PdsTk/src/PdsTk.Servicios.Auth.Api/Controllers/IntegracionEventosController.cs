using Microsoft.AspNetCore.Mvc;
using PdsTk.Aplicacion.Abstracciones.Persistencia;
using PdsTk.Contratos.Integracion;
using PdsTk.Dominio.Constantes;

namespace PdsTk.Servicios.Auth.Api.Controllers;

[ApiController]
[Route("api/integracion/eventos")]
public class IntegracionEventosController(
    IUsuarioRepository usuarioRepository,
    IConfiguration configuration) : ControllerBase
{
    private readonly IUsuarioRepository _usuarioRepository = usuarioRepository;
    private readonly IConfiguration _configuration = configuration;

    [HttpGet("usuarios")]
    public async Task<IActionResult> ObtenerEventosUsuarios(CancellationToken cancellationToken)
    {
        if (!Autorizado())
        {
            return Unauthorized(new { mensaje = "No autorizado para integracion." });
        }

        var roles = new[]
        {
            RolesSistema.Administrador,
            RolesSistema.Supervisor,
            RolesSistema.Agente,
            RolesSistema.Solicitante
        };

        var usuarios = new Dictionary<int, UsuarioSincronizadoEvento>();

        foreach (var rol in roles)
        {
            var lote = await _usuarioRepository.ListarPorRolAsync(rol, cancellationToken);
            foreach (var usuario in lote)
            {
                usuarios[usuario.Id] = new UsuarioSincronizadoEvento(
                    DateTime.UtcNow,
                    new UsuarioContrato(
                        usuario.Id,
                        usuario.Nombre,
                        usuario.Correo,
                        usuario.Rol?.Nombre ?? rol,
                        usuario.Activo));
            }
        }

        return Ok(usuarios.Values.OrderBy(x => x.Usuario.Id).ToArray());
    }

    private bool Autorizado()
    {
        var configuredKey = _configuration["Integracion:ApiKey"] ?? "PdsTk-Integration-Key-Dev";
        var requestKey = Request.Headers["X-Integration-Key"].FirstOrDefault();
        return string.Equals(configuredKey, requestKey, StringComparison.Ordinal);
    }
}
