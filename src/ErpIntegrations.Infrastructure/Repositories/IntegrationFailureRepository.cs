using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Domain.Entities;
using ErpIntegrations.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpIntegrations.Infrastructure.Repositories;

/// <summary>
/// Acceso a la bitacora de fallos de integracion.
/// </summary>
public sealed class IntegrationFailureRepository : IIntegrationFailureRepository
{
    private readonly DbContextOptions<ErpDbContext> _options;

    /// <summary>Creates a new instance of the <see cref="IntegrationFailureRepository"/> class.</summary>
    /// <param name="options">Contexto de persistencia.</param>
    public IntegrationFailureRepository(DbContextOptions<ErpDbContext> options) => _options = options;

    /// <inheritdoc />
    public async Task RecordAsync(IntegrationFailure failure, CancellationToken cancellationToken)
    {
        await using var db = new ErpDbContext(_options);
        db.IntegrationFailures.Add(failure);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<IntegrationFailure>> ListAsync(
        int take,
        CancellationToken cancellationToken)
    {
        await using var db = new ErpDbContext(_options);
        return await db.IntegrationFailures
            .AsNoTracking()
            .OrderByDescending(failure => failure.OccurredAt)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
