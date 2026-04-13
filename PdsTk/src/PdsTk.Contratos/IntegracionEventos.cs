namespace PdsTk.Contratos.Integracion;

public record UsuarioContrato(
    int Id,
    string Nombre,
    string Correo,
    string Rol,
    bool Activo);

public record PoliticaSlaContrato(
    int Id,
    string Nombre,
    string Descripcion,
    string Prioridad,
    int TiempoPrimeraRespuestaMinutos,
    int TiempoResolucionMinutos,
    bool Activo);

public record UsuarioSincronizadoEvento(DateTime FechaUtc, UsuarioContrato Usuario);

public record PoliticaSlaSincronizadaEvento(DateTime FechaUtc, PoliticaSlaContrato Politica);
