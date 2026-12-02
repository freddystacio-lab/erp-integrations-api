namespace ErpIntegrations.Application.Dtos;

/// <summary>
/// Proyeccion de un cliente hacia el cliente de la API.
/// </summary>
/// <param name="Id">Identificador interno del cliente.</param>
/// <param name="Code">Codigo de cliente en el ERP.</param>
/// <param name="Name">Razon social o nombre del cliente.</param>
/// <param name="TaxId">Identificador tributario.</param>
/// <param name="Email">Correo de contacto.</param>
/// <param name="CreatedAt">Momento de alta en UTC.</param>
public sealed record CustomerResponse(
    int Id,
    string Code,
    string Name,
    string? TaxId,
    string? Email,
    DateTime CreatedAt);
