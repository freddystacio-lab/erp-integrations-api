using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace ErpIntegrations.IntegrationTests.Infrastructure;

/// <summary>
/// Levanta la API real en memoria con SQLite y el ERP simulado.
/// Nota: los scripts de <c>db/</c> (schema, stored procedures y seed) no se ejecutan aqui,
/// porque requieren SQL Server. El esquema de los tests se genera con EnsureCreated.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    /// <summary>Creates a new instance of the <see cref="ApiFactory"/> class.</summary>
    public ApiFactory() => _connection.Open();

    /// <summary>ERP simulado usado por los tests.</summary>
    public FakeErpClient ErpClient { get; } = new();

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Database:Provider"] = "Sqlite",
                ["ConnectionStrings:Default"] = "DataSource=:memory:"
            });
        });

        builder.ConfigureServices(services =>
        {
            // La conexion SQLite en memoria vive mientras dure la factory: si se cierra,
            // la base de datos desaparece.
            services.RemoveAll<DbContextOptions<ErpDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.AddDbContext<ErpDbContext>(options => options.UseSqlite(_connection));

            // Se reemplaza el cliente HTTP real por el ERP simulado.
            services.RemoveAll<IErpClient>();
            services.AddSingleton<IErpClient>(ErpClient);
        });
    }

    /// <inheritdoc />
    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // El esquema de los tests se genera desde el modelo de EF Core:
        // los stored procedures de db/procedures requieren SQL Server y no se ejecutan aqui.
        using var scope = host.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ErpDbContext>();
        dbContext.Database.EnsureCreated();

        return host;
    }

    /// <inheritdoc />
    public override async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
        await base.DisposeAsync();
    }
}
