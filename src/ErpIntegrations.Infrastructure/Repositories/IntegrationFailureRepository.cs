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
    private readonly ErpDbContext _dbContext;

    /// <summary>Creates a new instance of the <see cref="IntegrationFailureRepository"/> class.</summary>
    /// <param name="dbContext">Contexto de persistencia.</param>
    public IntegrationFailureRepository(ErpDbContext dbContext) => _dbContext = dbContext;

    /// <inheritdoc />
    public void Add(IntegrationFailure failure) => _dbContext.IntegrationFailures.Add(failure);

    /// <inheritdoc />
    public async Task<IReadOnlyList<IntegrationFailure>> ListAsync(
        int take,
        CancellationToken cancellationToken) =>
        await _dbContext.IntegrationFailures
            .AsNoTracking()
            .OrderByDescending(failure => failure.OccurredAt)
            .Take(take)
            .ToListAsync(cancellationToken);
}
