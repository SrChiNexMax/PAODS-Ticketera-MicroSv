using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PdsTk.Aplicacion.CasosDeUso.Incidentes;
using PdsTk.Aplicacion.Servicios;
using PdsTk.Servicios.Incidentes.Api.Middleware;
using PdsTk.Servicios.Incidentes.Api.Services;
using PdsTk.Servicios.Incidentes.Persistencia.Extensions;

var builder = WebApplication.CreateBuilder(args);

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "PdsTk.Microservices";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "PdsTk.Frontend";
var jwtSecretKey = builder.Configuration["Jwt:SecretKey"] ?? "PdsTk-Dev-Secret-Key-2026-Change-This-Please";
var integracionOptions = new IntegracionSyncOptions
{
    ApiKey = builder.Configuration["Integracion:ApiKey"] ?? "PdsTk-Integration-Key-Dev",
    AuthEventosBaseUrl = builder.Configuration["Integracion:AuthEventosBaseUrl"] ?? "http://localhost:5031/",
    CatalogosEventosBaseUrl = builder.Configuration["Integracion:CatalogosEventosBaseUrl"] ?? "http://localhost:5033/",
    SyncIntervalSeconds = int.TryParse(builder.Configuration["Integracion:SyncIntervalSeconds"], out var intervalSeconds)
        ? intervalSeconds
        : 300
};

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "PdsTk Servicio Incidentes",
        Version = "v1"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddIncidentesPersistencia(builder.Configuration);
builder.Services.AddSingleton(integracionOptions);
builder.Services.AddHttpClient("integracion-auth", client =>
{
    client.BaseAddress = new Uri(integracionOptions.AuthEventosBaseUrl);
});
builder.Services.AddHttpClient("integracion-catalogos", client =>
{
    client.BaseAddress = new Uri(integracionOptions.CatalogosEventosBaseUrl);
});
builder.Services.AddSingleton<IIntegracionEventosSyncRunner, IntegracionEventosSyncRunner>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecretKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

builder.Services.AddAuthorization();

builder.Services.AddScoped<IAuditoriaService, AuditoriaService>();
builder.Services.AddScoped<ISlaService, SlaService>();
builder.Services.AddSingleton<ICodigoIncidenteService, CodigoIncidenteService>();

builder.Services.AddScoped<CrearIncidenteCasoUso>();
builder.Services.AddScoped<ListarIncidentesCasoUso>();
builder.Services.AddScoped<ObtenerDetalleIncidenteCasoUso>();
builder.Services.AddScoped<AsignarIncidenteCasoUso>();
builder.Services.AddScoped<CambiarEstadoIncidenteCasoUso>();
builder.Services.AddScoped<AgregarComentarioIncidenteCasoUso>();
builder.Services.AddScoped<ResolverIncidenteCasoUso>();
builder.Services.AddScoped<CerrarIncidenteCasoUso>();
builder.Services.AddHostedService<IntegracionEventosSyncHostedService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ApiExceptionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { servicio = "incidentes", estado = "ok", fechaUtc = DateTime.UtcNow }));
app.MapControllers();

app.Run();
