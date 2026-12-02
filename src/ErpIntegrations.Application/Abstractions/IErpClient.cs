using ErpIntegrations.Application.Integrations;

namespace ErpIntegrations.Application.Abstractions;

/// <summary>
/// Puerto de comunicacion con el ERP.
/// El ERP es el sistema maestro: desde aqui se consultan clientes, productos
/// y se devuelve el acuse de recibo de una orden sincronizada.
/// </summary>
public interface IErpClient
{
    /// <summary>Obtiene los datos maestros de un cliente.</summary>
    /// <param name="customerCode">Codigo de cliente en el ERP.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Datos del cliente segun el ERP.</returns>
    /// <exception cref="ErpNotFoundException">Si el ERP no conoce el cliente.</exception>
    /// <exception cref="ErpTransientException">Si el ERP falla de forma temporal.</exception>
    Task<ErpCustomerData> GetCustomerAsync(string customerCode, CancellationToken cancellationToken);

    /// <summary>Obtiene los datos maestros de un producto.</summary>
    /// <param name="sku">Codigo de producto en el ERP.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Datos del producto segun el ERP.</returns>
    /// <exception cref="ErpNotFoundException">Si el ERP no conoce el SKU.</exception>
    /// <exception cref="ErpTransientException">Si el ERP falla de forma temporal.</exception>
    Task<ErpProductData> GetProductAsync(string sku, CancellationToken cancellationToken);

    /// <summary>Entrega el acuse de recibo de una orden ya persistida.</summary>
    /// <param name="externalRef">Referencia de la orden en el ERP.</param>
    /// <param name="localOrderId">Identificador interno de la orden en esta API.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <exception cref="ErpNotFoundException">Si el ERP no conoce la orden.</exception>
    /// <exception cref="ErpTransientException">Si el ERP falla de forma temporal.</exception>
    Task AcknowledgeOrderAsync(string externalRef, string localOrderId, CancellationToken cancellationToken);
}
