namespace ErpIntegrations.Application.Dtos;

/// <summary>
/// Proyeccion de un producto hacia el cliente de la API.
/// </summary>
/// <param name="Id">Identificador interno del producto.</param>
/// <param name="Sku">Codigo de producto en el ERP.</param>
/// <param name="Name">Descripcion del producto.</param>
/// <param name="UnitPrice">Precio de lista de referencia.</param>
/// <param name="Currency">Moneda del precio.</param>
/// <param name="IsActive">Indica si el producto sigue vigente.</param>
/// <param name="CreatedAt">Momento de alta en UTC.</param>
public sealed record ProductResponse(
    int Id,
    string Sku,
    string Name,
    decimal UnitPrice,
    string Currency,
    bool IsActive,
    DateTime CreatedAt);
