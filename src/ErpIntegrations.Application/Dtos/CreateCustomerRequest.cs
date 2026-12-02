using System.ComponentModel.DataAnnotations;

namespace ErpIntegrations.Application.Dtos;

/// <summary>
/// Datos de alta de un cliente.
/// Las reglas de formato viven en los DataAnnotations para que la API responda
/// 400 sin llegar al servicio.
/// </summary>
public sealed class CreateCustomerRequest
{
    /// <summary>Codigo de cliente en el ERP.</summary>
    [Required(ErrorMessage = "El codigo del cliente es obligatorio.")]
    [StringLength(32, MinimumLength = 3, ErrorMessage = "El codigo debe tener entre 3 y 32 caracteres.")]
    [RegularExpression("^[A-Za-z0-9_-]+$", ErrorMessage = "El codigo solo admite letras, numeros, guion y guion bajo.")]
    public string Code { get; init; } = string.Empty;

    /// <summary>Razon social o nombre del cliente.</summary>
    [Required(ErrorMessage = "El nombre del cliente es obligatorio.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 200 caracteres.")]
    public string Name { get; init; } = string.Empty;

    /// <summary>RUT u otro identificador tributario.</summary>
    [StringLength(32, ErrorMessage = "El identificador tributario admite hasta 32 caracteres.")]
    public string? TaxId { get; init; }

    /// <summary>Correo de contacto.</summary>
    [EmailAddress(ErrorMessage = "El correo no tiene un formato valido.")]
    [StringLength(256, ErrorMessage = "El correo admite hasta 256 caracteres.")]
    public string? Email { get; init; }
}
