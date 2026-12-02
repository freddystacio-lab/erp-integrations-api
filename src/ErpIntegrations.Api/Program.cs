using ErpIntegrations.Api.ExceptionHandling;
using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Infrastructure;
using ErpIntegrations.Infrastructure.Integrations;
using ErpIntegrations.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Version = "v1",
        Title = "ERP Integrations API",
        Description =
            "API REST que recibe ordenes del ERP, las transforma al modelo propio " +
            "y las expone con el detalle de la transformacion aplicada.",
        Contact = new OpenApiContact { Name = "Jorge Galleguillos Schultzki" },
        License = new OpenApiLicense { Name = "MIT" }
    });
});

// Configuracion de la comunicacion con el ERP.
builder.Services.Configure<ErpOptions>(builder.Configuration.GetSection(ErpOptions.SectionName));

// TimeProvider inyectado: los servicios no leen el reloj del sistema directamente,
// asi los tests pueden fijar la hora.
builder.Services.AddSingleton(TimeProvider.System);

// Repositorios, mapeos y casos de uso.
builder.Services.AddErpInfrastructure();

// Base de datos.
// SQL Server es el proveedor por defecto (produccion y staging).
// SQLite queda disponible solo para el modo demo local, cuando no hay Docker.
var databaseProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
var connectionString = builder.Configuration.GetConnectionString("Default");
var useSqliteDemo = databaseProvider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase);

if (useSqliteDemo)
{
    builder.Services.AddDbContext<ErpDbContext>(options => options.UseSqlite(connectionString));
}
else
{
    builder.Services.AddDbContext<ErpDbContext>(options => options.UseSqlServer(connectionString));
}

// Cliente HTTP del ERP: el BaseAddress y el timeout salen de la seccion "Erp".
builder.Services.AddHttpClient<IErpClient, ErpClient>((serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<ErpOptions>>().Value;
    client.BaseAddress = new Uri(options.BaseUrl, UriKind.Absolute);
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
});

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseExceptionHandler();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "ERP Integrations API v1");
    options.DocumentTitle = "ERP Integrations API";
    options.DisplayRequestDuration();
});

app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "erp-integrations-api" }))
    .WithTags("Health")
    .ExcludeFromDescription();

// Modo demo local con SQLite: crea el esquema si no existe para poder probar sin Docker.
// En SQL Server el esquema lo aplica db/schema.sql, nunca la aplicacion.
if (useSqliteDemo && app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
}

app.Run();

/// <summary>
/// Marcador de la clase Program para que <c>WebApplicationFactory</c> pueda
/// levantar la API en los tests de integracion.
/// </summary>
public partial class Program
{
}
