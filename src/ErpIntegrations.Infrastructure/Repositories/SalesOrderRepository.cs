using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Domain.Entities;
using ErpIntegrations.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpIntegrations.Infrastructure.Repositories;

/// <summary>
/// Acceso a datos de las ordenes de venta.
/// </summary>
public sealed class SalesOrderRepository : ISalesOrderRepository
{
    private readonly ErpDbContext _dbContext;

    /// <summary>Creates a new instance of the <see cref="SalesOrderRepository"/> class.</summary>
    /// <param name="dbContext">Contexto de persistencia.</param>
    public SalesOrderRepository(ErpDbContext dbContext) => _dbContext = dbContext;

    /// <inheritdoc />
    public async Task<SalesOrder?> GetByExternalRefAsync(
        string externalRef,
        CancellationToken cancellationToken) =>
        await _dbContext.SalesOrders
            .Include(order => order.Customer)
            .Include(order => order.Lines)
            .ThenInclude(line => line.Product)
            .FirstOrDefaultAsync(order => order.ExternalRef == externalRef, cancellationToken);

    /// <inheritdoc />
    public async Task<SalesOrder?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        await _dbContext.SalesOrders
            .AsNoTracking()
            .Include(order => order.Customer)
            .Include(order => order.Lines)
            .ThenInclude(line => line.Product)
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);

    /// <inheritdoc />
    public async Task<SalesOrder?> InsertOrGetExistingAsync(SalesOrder order, CancellationToken cancellationToken)
    {
        _dbContext.SalesOrders.Add(order);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException)
        {
            // EF revierte la transacción. Recargar el grafo ganador sin cambios pendientes.
            _dbContext.ChangeTracker.Clear();
            var winner = await GetByExternalRefAsync(order.ExternalRef, cancellationToken);
            if (winner is null)
            {
                throw;
            }

            return winner;
        }
    }
}
