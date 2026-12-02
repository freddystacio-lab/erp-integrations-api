using ErpIntegrations.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpIntegrations.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mapeo de la tabla <c>SalesOrderLines</c>.
/// </summary>
public sealed class SalesOrderLineConfiguration : IEntityTypeConfiguration<SalesOrderLine>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<SalesOrderLine> builder)
    {
        builder.ToTable("SalesOrderLines");

        builder.HasKey(line => line.Id);

        builder.Property(line => line.Quantity)
            .IsRequired();

        builder.Property(line => line.UnitPrice)
            .HasPrecision(18, 2);

        builder.Property(line => line.DiscountPercent)
            .HasPrecision(5, 2);

        builder.Property(line => line.LineTotal)
            .HasPrecision(18, 2);

        // Indice de apoyo a los reportes por producto.
        // La clave foranea ProductId es shadow (no existe en el dominio), por eso
        // el indice se declara por nombre de propiedad y no por lambda.
        builder.HasIndex("ProductId")
            .HasDatabaseName("IX_SalesOrderLines_ProductId");

        builder.HasOne(line => line.SalesOrder)
            .WithMany(order => order.Lines)
            .HasForeignKey("SalesOrderId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(line => line.Product)
            .WithMany(product => product.OrderLines)
            .HasForeignKey("ProductId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);
    }
}
