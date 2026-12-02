using ErpIntegrations.Application.Contracts;
using ErpIntegrations.Domain.Entities;

namespace ErpIntegrations.Application.Mapping;

/// <summary>
/// Traduce el payload del ERP al modelo propio.
/// El mapeo es explicito: cada campo del ERP tiene una regla de conversion conocida.
/// </summary>
public interface IErpOrderMapper
{
    /// <summary>
    /// Convierte la orden del ERP en una entidad de dominio.
    /// </summary>
    /// <param name="source">Payload de la orden segun el ERP.</param>
    /// <param name="customer">Cliente ya resuelto en el modelo propio.</param>
    /// <param name="productsBySku">Catalogo resuelto, indexado por SKU.</param>
    /// <returns>Orden de venta lista para persistir.</returns>
    /// <exception cref="Integrations.ErpPayloadMappingException">
    /// Si algun dato del payload no se puede convertir al modelo propio.
    /// </exception>
    SalesOrder Map(ErpOrderRequest source, Customer customer, IReadOnlyDictionary<string, Product> productsBySku);
}
