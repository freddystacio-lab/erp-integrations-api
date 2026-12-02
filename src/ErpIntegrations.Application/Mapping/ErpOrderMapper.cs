using System.Globalization;
using ErpIntegrations.Application.Contracts;
using ErpIntegrations.Application.Integrations;
using ErpIntegrations.Domain.Entities;
using ErpIntegrations.Domain.Exceptions;

namespace ErpIntegrations.Application.Mapping;

/// <summary>
/// Mapeo explicito del payload del ERP al modelo propio.
/// Vive en la capa de aplicacion porque es logica pura: no habla con el ERP ni con la base de datos.
/// </summary>
public sealed class ErpOrderMapper : IErpOrderMapper
{
    /// <inheritdoc />
    public SalesOrder Map(
        ErpOrderRequest source,
        Customer customer,
        IReadOnlyDictionary<string, Product> productsBySku)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentNullException.ThrowIfNull(productsBySku);

        var externalRef = source.OrderNumber?.Trim() ?? string.Empty;
        if (externalRef.Length == 0)
        {
            throw new ErpPayloadMappingException("La orden no trae el numero de referencia (orderNo).");
        }

        var customerCode = source.CustomerCode?.Trim() ?? string.Empty;
        if (customerCode.Length == 0)
        {
            throw new ErpPayloadMappingException($"La orden {externalRef} no trae el codigo de cliente (custCode).");
        }

        var currency = source.Currency?.Trim().ToUpperInvariant() ?? string.Empty;
        if (currency.Length != 3 || !currency.All(char.IsLetter))
        {
            throw new ErpPayloadMappingException(
                $"La moneda '{source.Currency}' de la orden {externalRef} no es un codigo ISO 4217 valido.");
        }

        // El ERP manda la fecha como texto ISO 8601. Se parsea con la cultura invariante
        // para que el resultado no dependa del locale del servidor.
        if (!DateTimeOffset.TryParse(
                source.OrderDate,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var orderedAt))
        {
            throw new ErpPayloadMappingException(
                $"La fecha '{source.OrderDate}' de la orden {externalRef} no es una fecha ISO 8601 valida.");
        }

        if (source.Items is null || source.Items.Count == 0)
        {
            throw new ErpPayloadMappingException($"La orden {externalRef} no trae lineas de detalle.");
        }

        var order = new SalesOrder(externalRef, customer, currency, orderedAt.UtcDateTime);

        foreach (var item in source.Items)
        {
            var sku = item.Sku?.Trim() ?? string.Empty;
            if (sku.Length == 0)
            {
                throw new ErpPayloadMappingException($"La orden {externalRef} tiene una linea sin SKU.");
            }

            if (!productsBySku.TryGetValue(sku, out var product))
            {
                throw new ErpPayloadMappingException(
                    $"El SKU '{sku}' de la orden {externalRef} no existe en el catalogo.");
            }

            try
            {
                order.AddLine(product, item.Qty, item.Price, item.DiscPct);
            }
            catch (DomainValidationException ex)
            {
                // Las reglas del dominio (cantidad, precio, descuento) se reportan como
                // error de mapeo: para el consumidor es un dato invalido del ERP.
                throw new ErpPayloadMappingException(
                    $"La linea del SKU '{sku}' de la orden {externalRef} es invalida: {ex.Message}",
                    ex);
            }
        }

        order.RecalculateTotal();
        return order;
    }
}
