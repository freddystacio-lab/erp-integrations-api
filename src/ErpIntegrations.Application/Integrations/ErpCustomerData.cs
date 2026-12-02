using System.Text.Json.Serialization;

namespace ErpIntegrations.Application.Integrations;

/// <summary>
/// Datos maestros de un cliente segun los entrega el ERP.
/// </summary>
public sealed class ErpCustomerData
{
    /// <summary>Codigo de cliente en el ERP.</summary>
    [JsonPropertyName("customerCode")]
    public string Code { get; init; } = string.Empty;

    /// <summary>Razon social o nombre del cliente.</summary>
    [JsonPropertyName("customerName")]
    public string Name { get; init; } = string.Empty;

    /// <summary>Identificador tributario del cliente.</summary>
    [JsonPropertyName("taxId")]
    public string? TaxId { get; init; }

    /// <summary>Correo de contacto.</summary>
    [JsonPropertyName("email")]
    public string? Email { get; init; }

    /// <summary>Indica si el cliente esta habilitado para operar en el ERP.</summary>
    [JsonPropertyName("active")]
    public bool IsActive { get; init; } = true;
}
