# Arquitectura de microservicios (Fase 2)

## Objetivo
Completar la evolucion del backend a microservicios con:
1. Base de datos separada por servicio.
2. Contratos y eventos de integracion entre servicios.
3. Separacion clara entre capa de servicio y capa de persistencia.

## Topologia actual

1. `PdsTk.Api` (Gateway)
- Entrada unica: `http://localhost:5030`.
- Rutas:
  - `/api/auth/*` -> Auth
  - `/api/incidentes/*` -> Incidentes
  - `/api/catalogos/*` -> Catalogos

2. `PdsTk.Servicios.Auth.Api`
3. `PdsTk.Servicios.Incidentes.Api`
4. `PdsTk.Servicios.Catalogos.Api`
5. `PdsTk.DbMigrator`

## Base de datos por servicio

Se configuraron tres bases independientes:

1. `PdsTkAuthDb`
- Consumida por Auth.

2. `PdsTkIncidentesDb`
- Consumida por Incidentes.

3. `PdsTkCatalogosDb`
- Consumida por Catalogos.

El migrador aplica migraciones y seed a las 3 bases al inicio.

## Contratos y eventos entre servicios

Se creo el proyecto de contratos compartidos:

- `src/PdsTk.Contratos`

Incluye contratos/eventos de integracion:

1. `UsuarioContrato`
2. `PoliticaSlaContrato`
3. `UsuarioSincronizadoEvento`
4. `PoliticaSlaSincronizadaEvento`

### Publicacion de eventos

1. Auth publica snapshot de usuarios:
- `GET /api/integracion/eventos/usuarios`
- Header requerido: `X-Integration-Key`

2. Catalogos publica snapshot de politicas SLA:
- `GET /api/integracion/eventos/politicas-sla`
- Header requerido: `X-Integration-Key`

### Consumo de eventos

Incidentes ejecuta sincronizacion periodica (HostedService):

- `IntegracionEventosSyncHostedService`
- Consume eventos desde Auth y Catalogos.
- Aplica proyecciones locales mediante `IIntegracionProyeccionStore`.

## Separacion servicio vs persistencia

Persistencia dedicada por servicio:

1. `PdsTk.Servicios.Auth.Persistencia`
2. `PdsTk.Servicios.Incidentes.Persistencia`
3. `PdsTk.Servicios.Catalogos.Persistencia`

Cada API registra su persistencia mediante extensiones DI:

1. `AddAuthPersistencia(...)`
2. `AddIncidentesPersistencia(...)`
3. `AddCatalogosPersistencia(...)`

`PdsTk.Infraestructura` queda como base compartida de EF:

- `PdsTkDbContext`
- configuraciones de entidades
- migraciones
- inicializacion/seed

## Docker compose

`docker-compose.yml` levanta:

1. `pdstk-db`
2. `pdstk-db-migrator`
3. `pdstk-auth-api`
4. `pdstk-catalogos-api`
5. `pdstk-incidentes-api`
6. `pdstk-api-gateway`

Con variables para:

- `ConnectionStrings__AuthDb`
- `ConnectionStrings__IncidentesDb`
- `ConnectionStrings__CatalogosDb`
- `Integracion__ApiKey`
- URLs de eventos para sincronizacion en Incidentes

## Ejecucion

```bash
docker compose up --build
```

## Validacion aplicada

1. `dotnet build PdsTk.sln -v minimal`
2. `dotnet test PdsTk.sln -v minimal`
3. `docker compose config`
