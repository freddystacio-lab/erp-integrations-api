using Microsoft.EntityFrameworkCore;
using ErpIntegrations.Domain.Entities;

namespace ErpIntegrations.Infrastructure.Persistence;

/// <summary>
/// Contexto de persistencia de la integracion.
/// El esquema se define con Fluent API en <c>Persistence/Configurations</c> para que
/// el dominio no dependa de EF Core.
/// </summary>
public sealed class ErpDbContext : DbContext
{
    /// <summary>Creates a new instance of the <see cref="ErpDbContext"/> class.</summary>
    /// <param name="options">Opciones de configuracion del contexto.</param>
    public ErpDbContext(DbContextOptions<ErpDbContext> options)
        : base(options)
    {
    }

    /// <summary>Clientes sincronizados desde el ERP.</summary>
    public DbSet<Customer> Customers => Set<Customer>();

    /// <summary>Catalogo de productos sincronizado desde el ERP.</summary>
    public DbSet<Product> Products => Set<Product>();

    /// <summary>Ordenes de venta recibidas desde el ERP.</summary>
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();

    /// <summary>Lineas de detalle de las ordenes.</summary>
    public DbSet<SalesOrderLine> SalesOrderLines => Set<SalesOrderLine>();

    /// <summary>Bitacora de fallos de integracion.</summary>
    public DbSet<IntegrationFailure> IntegrationFailures => Set<IntegrationFailure>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ErpDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
