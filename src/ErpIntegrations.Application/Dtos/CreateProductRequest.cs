using System.ComponentModel.DataAnnotations;

namespace ErpIntegrations.Application.Dtos;

/// <summary>
/// Datos de alta de un producto del catalogo.
/// </summary>
public sealed class CreateProductRequest
{
    /// <summary>Codigo de producto en el ERP.</summary>
    [Required(ErrorMessage = "El SKU del producto es obligatorio.")]
    [StringLength(32, MinimumLength = 3, ErrorMessage = "El SKU debe tener entre 3 y 32 caracteres.")]
    [RegularExpression("^[A-Za-z0-9_-]+$", ErrorMessage = "El SKU solo admite letras, numeros, guion y guion bajo.")]
    public string Sku { get; init; } = string.Empty;

    /// <summary>Descripcion del producto.</summary>
    [Required(ErrorMessage = "El nombre del producto es obligatorio.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 200 caracteres.")]
    public string Name { get; init; } = string.Empty;

    /// <summary>Precio de lista de referencia.</summary>
    [Range(0, 1_000_000_000, ErrorMessage = "El precio debe estar entre 0 y 1.000.000.000.")]
    public decimal UnitPrice { get; init; }

    /// <summary>Codigo de moneda ISO 4217.</summary>
    [Required(ErrorMessage = "La moneda es obligatoria.")]
    [RegularExpression("^[A-Za-z]{3}$", ErrorMessage = "La moneda debe ser un codigo ISO 4217 de 3 letras.")]
    public string Currency { get; init; } = "CLP";

    /// <summary>Indica si el producto queda activo en el catalogo.</summary>
    public bool IsActive { get; init; } = true;
}
