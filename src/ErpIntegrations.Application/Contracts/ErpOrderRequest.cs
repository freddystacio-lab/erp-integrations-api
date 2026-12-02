using System.Text.Json.Serialization;

namespace ErpIntegrations.Application.Contracts;

/// <summary>
/// Payload de la orden tal como lo entrega el ERP.
/// Los nombres de campo son los del ERP, no los del modelo propio: la traduccion
/// se hace de forma explicita en <see cref="Mapping.IErpOrderMapper"/>.
/// No lleva DataAnnotations a proposito: si el ERP manda un dato invalido,
// ese dato debe quedar registrado en la bitacora de fallos, no rechazado en silencio
/// por el framework de validacion automatico.
/// </summary>
public sealed class ErpOrderRequest
{
    /// <summary>Numero de la orden en el ERP. Es la clave de idempotencia.</summary>
    [JsonPropertyName("orderNo")]
    public string OrderNumber { get; init; } = string.Empty;

    /// <summary>Codigo del cliente en el ERP.</summary>
    [JsonPropertyName("custCode")]
    public string CustomerCode { get; init; } = string.Empty;

    /// <summary>Fecha de emision de la orden en formato ISO 8601.</summary>
    [JsonPropertyName("orderDate")]
    public string OrderDate { get; init; } = string.Empty;

    /// <summary>Codigo de moneda ISO 4217.</summary>
    [JsonPropertyName("curr")]
    public string Currency { get; init; } = string.Empty;

    /// <summary>Lineas de detalle de la orden.</summary>
    [JsonPropertyName("items")]
    public List<ErpOrderLineRequest> Items { get; init; } = [];
}

/// <summary>
/// Linea de detalle de la orden segun el contrato del ERP.
/// </summary>
public sealed class ErpOrderLineRequest
{
    /// <summary>Codigo de producto en el ERP.</summary>
    [JsonPropertyName("sku")]
    public string Sku { get; init; } = string.Empty;

    /// <summary>Cantidad vendida.</summary>
    [JsonPropertyName("qty")]
    public int Qty { get; init; }

    /// <summary>Precio unitario cobrado por el ERP.</summary>
    [JsonPropertyName("price")]
    public decimal Price { get; init; }

    /// <summary>Descuento aplicado a la linea, entre 0 y 100.</summary>
    [JsonPropertyName("discPct")]
    public decimal DiscPct { get; init; }
}
