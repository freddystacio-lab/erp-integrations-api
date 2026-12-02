using ErpIntegrations.Application.Common;
using ErpIntegrations.Application.Contracts;
using ErpIntegrations.Application.Dtos;

namespace ErpIntegrations.Application.Abstractions;

/// <summary>
/// Casos de uso de la sincronizacion de ordenes con el ERP.
/// </summary>
public interface IOrderSyncService
{
    /// <summary>
    /// Recibe una orden del ERP, la transforma al modelo propio y la persiste.
    /// </summary>
    /// <param name="request">Payload de la orden segun el contrato del ERP.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Orden sincronizada o error de aplicacion.</returns>
    Task<OperationResult<SalesOrderResponse>> SyncOrderAsync(
        ErpOrderRequest request,
        CancellationToken cancellationToken);

    /// <summary>Consulta el estado de una orden ya sincronizada.</summary>
    /// <param name="externalRef">Referencia de la orden en el ERP.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Orden encontrada o error <c>not_found</c>.</returns>
    Task<OperationResult<SalesOrderResponse>> GetByExternalRefAsync(
        string externalRef,
        CancellationToken cancellationToken);
}
