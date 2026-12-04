using ErpIntegrations.Domain.Entities;

namespace ErpIntegrations.Application.Abstractions;

/// <summary>
/// Puerto de acceso a las ordenes de venta. La implementacion real usa EF Core.
/// </summary>
public interface ISalesOrderRepository
{
    /// <summary>Busca una orden por su referencia en el ERP.</summary>
    /// <param name="externalRef">Referencia de la orden en el ERP.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>La orden con sus lineas, cliente y productos, o <c>null</c> si no existe.</returns>
    Task<SalesOrder?> GetByExternalRefAsync(string externalRef, CancellationToken cancellationToken);

    /// <summary>Busca una orden por su identificador interno.</summary>
    /// <param name="id">Identificador interno de la orden.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>La orden o <c>null</c> si no existe.</returns>
    Task<SalesOrder?> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Guarda la orden o devuelve la orden ganadora de una entrega paralela.</summary>
    /// <param name="order">Orden a agregar.</param>
    Task<SalesOrder?> InsertOrGetExistingAsync(SalesOrder order, CancellationToken cancellationToken);
}
