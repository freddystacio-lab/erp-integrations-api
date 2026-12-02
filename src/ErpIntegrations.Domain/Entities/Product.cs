using ErpIntegrations.Domain.Exceptions;

namespace ErpIntegrations.Domain.Entities;

/// <summary>
/// Producto del catalogo sincronizado desde el ERP.
/// El precio de lista sirve de referencia; el precio aplicado a la orden lo manda el ERP.
/// </summary>
public sealed class Product
{
    /// <summary>
    /// Creates a new instance of the <see cref="Product"/> class.
    /// </summary>
    /// <param name="sku">Codigo de producto en el ERP. Se normaliza a mayusculas.</param>
    /// <param name="name">Descripcion del producto.</param>
    /// <param name="unitPrice">Precio de lista de referencia.</param>
    /// <param name="currency">Codigo ISO 4217 de la moneda del precio.</param>
    /// <param name="isActive">Indica si el producto sigue vigente en el catalogo.</param>
    /// <param name="createdAt">Momento de alta en UTC.</param>
    /// <exception cref="DomainValidationException">Si el SKU, el nombre o la moneda no son validos.</exception>
    public Product(
        string sku,
        string name,
        decimal unitPrice,
        string currency,
        bool isActive = true,
        DateTime? createdAt = null)
    {
        if (string.IsNullOrWhiteSpace(sku))
        {
            throw new DomainValidationException("El SKU del producto es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainValidationException("El nombre del producto es obligatorio.");
        }

        if (unitPrice < 0m)
        {
            throw new DomainValidationException("El precio del producto no puede ser negativo.");
        }

        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
        {
            throw new DomainValidationException("La moneda debe ser un codigo ISO 4217 de 3 letras.");
        }

        Sku = sku.Trim().ToUpperInvariant();
        Name = name.Trim();
        UnitPrice = unitPrice;
        Currency = currency.Trim().ToUpperInvariant();
        IsActive = isActive;
        CreatedAt = createdAt ?? DateTime.UtcNow;
    }

    /// <summary>Constructor sin parametros requerido por EF Core para materializar la entidad.</summary>
    private Product()
    {
    }

    /// <summary>Identificador interno de la base de datos.</summary>
    public int Id { get; private set; }

    /// <summary>Codigo de producto en el ERP.</summary>
    public string Sku { get; private set; } = string.Empty;

    /// <summary>Descripcion del producto.</summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>Precio de lista de referencia.</summary>
    public decimal UnitPrice { get; private set; }

    /// <summary>Codigo ISO 4217 de la moneda del precio.</summary>
    public string Currency { get; private set; } = string.Empty;

    /// <summary>Indica si el producto sigue vigente en el catalogo.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Momento de alta en UTC.</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Lineas de orden que referencian este producto.</summary>
    public List<SalesOrderLine> OrderLines { get; private set; } = [];

    /// <summary>
    /// Actualiza el producto con la informacion vigente del ERP.
    /// </summary>
    /// <param name="name">Descripcion informada por el ERP.</param>
    /// <param name="listPrice">Precio de lista informado por el ERP.</param>
    /// <param name="currency">Moneda informada por el ERP.</param>
    /// <param name="isActive">Vigencia del producto en el catalogo.</param>
    public void UpdateFromErp(string name, decimal listPrice, string currency, bool isActive)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            Name = name.Trim();
        }

        if (listPrice >= 0m)
        {
            UnitPrice = listPrice;
        }

        if (!string.IsNullOrWhiteSpace(currency) && currency.Trim().Length == 3)
        {
            Currency = currency.Trim().ToUpperInvariant();
        }

        IsActive = isActive;
    }

    /// <summary>Marca el producto como no vigente sin borrarlo del historico.</summary>
    public void Deactivate() => IsActive = false;
}
