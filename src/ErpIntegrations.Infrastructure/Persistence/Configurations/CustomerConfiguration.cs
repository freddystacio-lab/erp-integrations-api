using ErpIntegrations.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpIntegrations.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mapeo de la tabla <c>Customers</c>.
/// </summary>
public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");

        builder.HasKey(customer => customer.Id);

        builder.Property(customer => customer.Code)
            .HasMaxLength(32)
            .IsRequired();

        // El codigo es la clave de negocio: debe ser unico para que la sincronizacion
        // con el ERP no genere clientes duplicados.
        builder.HasIndex(customer => customer.Code)
            .IsUnique()
            .HasDatabaseName("UX_Customers_Code");

        builder.Property(customer => customer.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(customer => customer.TaxId)
            .HasMaxLength(32);

        builder.Property(customer => customer.Email)
            .HasMaxLength(256);

        // Indice unico filtrado: en SQL Server los NULL se consideran iguales entre si,
        // asi que sin el filtro solo se podria guardar un cliente sin correo.
        builder.HasIndex(customer => customer.Email)
            .IsUnique()
            .HasFilter("[Email] IS NOT NULL")
            .HasDatabaseName("UX_Customers_Email");

        builder.Property(customer => customer.CreatedAt)
            .HasColumnType("datetime2");
    }
}
