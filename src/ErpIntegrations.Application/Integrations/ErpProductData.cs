using System.Text.Json.Serialization;

namespace ErpIntegrations.Application.Integrations;

/// <summary>
/// Datos maestros de un producto segun los entrega el ERP.
/// </summary>
public sealed class ErpProductData
{
    /// <summary>Codigo de producto en el ERP.</summary>
    [JsonPropertyName("sku")]
    public string Sku { get; init; } = string.Empty;

    /// <summary>Descripcion del producto.</summary>
    [JsonPropertyName("description")]
    public string Name { get; init; } = string.Empty;

    /// <summary>Precio de lista vigente.</summary>
    [JsonPropertyName("listPrice")]
    public decimal ListPrice { get; init; }

    /// <summary>Codigo de moneda ISO 4217 del precio.</summary>
    [JsonPropertyName("currency")]
    public string Currency { get; init; } = "CLP";

    /// <summary>Indica si el producto sigue vigente en el catalogo.</summary>
    [JsonPropertyName("active")]
    public bool IsActive { get; init; } = true;
}
