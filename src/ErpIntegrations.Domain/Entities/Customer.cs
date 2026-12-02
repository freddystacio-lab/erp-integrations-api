using ErpIntegrations.Domain.Exceptions;

namespace ErpIntegrations.Domain.Entities;

/// <summary>
/// Cliente del ERP ya sincronizado en la base local.
/// El ERP es el maestro: esta entidad es la proyeccion que usa la API para responder.
/// </summary>
public sealed class Customer
{
    /// <summary>
    /// Creates a new instance of the <see cref="Customer"/> class.
    /// </summary>
    /// <param name="code">Codigo de cliente en el ERP. Se normaliza a mayusculas.</param>
    /// <param name="name">Razon social o nombre del cliente.</param>
    /// <param name="taxId">RUT u otro identificador tributario.</param>
    /// <param name="email">Correo de contacto.</param>
    /// <param name="createdAt">Momento de alta en UTC.</param>
    /// <exception cref="DomainValidationException">Si el codigo o el nombre vienen vacios.</exception>
    public Customer(string code, string name, string? taxId = null, string? email = null, DateTime? createdAt = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainValidationException("El codigo del cliente es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainValidationException("El nombre del cliente es obligatorio.");
        }

        // El codigo se normaliza a mayusculas porque el ERP lo entrega con mayusculas
        // en unos ambiente y en minusculas en otros: sin normalizar, la misma clave
        // se duplicaria en la base.
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        TaxId = taxId?.Trim();
        Email = email?.Trim().ToLowerInvariant();
        CreatedAt = createdAt ?? DateTime.UtcNow;
    }

    /// <summary>Constructor sin parametros requerido por EF Core para materializar la entidad.</summary>
    private Customer()
    {
    }

    /// <summary>Identificador interno de la base de datos.</summary>
    public int Id { get; private set; }

    /// <summary>Codigo de cliente en el ERP.</summary>
    public string Code { get; private set; } = string.Empty;

    /// <summary>Razon social o nombre del cliente.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>RUT u otro identificador tributario.</summary>
    public string? TaxId { get; private set; }

    /// <summary>Correo de contacto.</summary>
    public string? Email { get; private set; }

    /// <summary>Momento de alta en UTC.</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Ordenes asociadas al cliente.</summary>
    public List<SalesOrder> Orders { get; private set; } = [];

    /// <summary>
    /// Actualiza los datos de contacto con los que devuelve el ERP.
    /// </summary>
    /// <param name="name">Razon social informada por el ERP.</param>
    /// <param name="taxId">Identificador tributario informado por el ERP.</param>
    /// <param name="email">Correo informado por el ERP.</param>
    public void UpdateFromErp(string name, string? taxId, string? email)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            Name = name.Trim();
        }

        TaxId = taxId?.Trim();
        Email = email?.Trim().ToLowerInvariant();
    }
}
