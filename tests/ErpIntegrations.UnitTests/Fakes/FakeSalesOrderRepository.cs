using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Domain.Entities;

namespace ErpIntegrations.UnitTests.Fakes;

/// <summary>
/// Ordenes en memoria para los tests de la capa de aplicacion.
/// </summary>
public sealed class FakeSalesOrderRepository : ISalesOrderRepository
{
    private readonly List<SalesOrder> _orders = [];

    /// <summary>Ordenes almacenadas en el fake.</summary>
    public IReadOnlyCollection<SalesOrder> Items => _orders;

    /// <inheritdoc />
    public Task<SalesOrder?> GetByExternalRefAsync(string externalRef, CancellationToken cancellationToken) =>
        Task.FromResult(_orders.FirstOrDefault(order => order.ExternalRef == externalRef));

    /// <inheritdoc />
    public Task<SalesOrder?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(_orders.FirstOrDefault(order => order.Id == id));

    /// <inheritdoc />
    public Task<SalesOrder?> InsertOrGetExistingAsync(SalesOrder order, CancellationToken cancellationToken)
    {
        _orders.Add(order);
        return Task.FromResult<SalesOrder?>(null);
    }
}
