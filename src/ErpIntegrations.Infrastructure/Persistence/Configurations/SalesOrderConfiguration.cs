using ErpIntegrations.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpIntegrations.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mapeo de la tabla <c>SalesOrders</c>.
/// </summary>
public sealed class SalesOrderConfiguration : IEntityTypeConfiguration<SalesOrder>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SalesOrder> builder)
    {
        builder.ToTable("SalesOrders");

        builder.HasKey(order => order.Id);

        builder.Property(order => order.ExternalRef)
            .HasMaxLength(64)
            .IsRequired();

        // Indice unico sobre la referencia del ERP: es el mecanismo que garantiza
        // la idempotencia de la sincronizacion a nivel de base de datos, no solo en memoria.
        builder.HasIndex(order => order.ExternalRef)
            .IsUnique()
            .HasDatabaseName("UX_SalesOrders_ExternalRef");

        // Indice no clustered de apoyo al reporte por rango de fechas (usp_GetOrdersByDateRange).
        builder.HasIndex(order => order.CreatedAt)
            .HasDatabaseName("IX_SalesOrders_CreatedAt");

        builder.Property(order => order.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(order => order.Total)
            .HasPrecision(18, 2);

        builder.Property(order => order.Currency)
            .HasMaxLength(3)
            .IsFixedLength()
            .IsRequired();

        builder.Property(order => order.CreatedAt)
            .HasColumnType("datetime2");

        // La clave foranea es shadow: el dominio no expone ids de otras entidades,
        // solo las navegaciones, y asi no se pueden crear ordenes huerfanas.
        builder.HasOne(order => order.Customer)
            .WithMany(customer => customer.Orders)
            .HasForeignKey("CustomerId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
