using ErpIntegrations.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpIntegrations.Infrastructure.Persistence.Configurations;

/// <summary>
/// Mapeo de la tabla <c>IntegrationFailures</c>, la bitacora de la integracion.
/// </summary>
public sealed class IntegrationFailureConfiguration : IEntityTypeConfiguration<IntegrationFailure>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<IntegrationFailure> builder)
    {
        builder.ToTable("IntegrationFailures");

        builder.HasKey(failure => failure.Id);

        builder.Property(failure => failure.Source)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(failure => failure.ExternalRef)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(failure => failure.Reason)
            .HasMaxLength(1000)
            .IsRequired();

        // El payload se guarda truncado, pero sin limite de longitud: en SQL Server
        // el tipo por defecto de EF Core para un string sin tamano fijo es nvarchar(max).
        // No se fija el tipo a proposito, para que el esquema tambien se pueda crear
        // sobre SQLite en el modo demo local y en los tests.
        builder.Property(failure => failure.Payload);

        builder.Property(failure => failure.OccurredAt)
            .HasColumnType("datetime2");

        // Indice no clustered de apoyo al reporte de fallos por fecha.
        builder.HasIndex(failure => failure.OccurredAt)
            .HasDatabaseName("IX_IntegrationFailures_OccurredAt");

        builder.HasIndex(failure => failure.ExternalRef)
            .HasDatabaseName("IX_IntegrationFailures_ExternalRef");
    }
}
