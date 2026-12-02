using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Infrastructure.Persistence;

namespace ErpIntegrations.Infrastructure.Repositories;

/// <summary>
/// Unidad de trabajo sobre EF Core.
/// </summary>
public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly ErpDbContext _dbContext;

    /// <summary>Creates a new instance of the <see cref="EfUnitOfWork"/> class.</summary>
    /// <param name="dbContext">Contexto de persistencia.</param>
    public EfUnitOfWork(ErpDbContext dbContext) => _dbContext = dbContext;

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
