using ErpIntegrations.Domain.Enums;
using ErpIntegrations.Domain.Exceptions;

namespace ErpIntegrations.Domain.Entities;

/// <summary>
/// Orden de venta recibida desde el ERP y persistida en el modelo propio.
/// </summary>
public sealed class SalesOrder
{
    /// <summary>
    /// Creates a new instance of the <see cref="SalesOrder"/> class.
    /// </summary>
    /// <param name="externalRef">Referencia de la orden en el ERP. Es la clave de idempotencia.</param>
    /// <param name="customer">Cliente al que pertenece la orden.</param>
    /// <param name="currency">Codigo ISO 4217 de la moneda de la orden.</param>
    /// <param name="createdAt">Fecha de emision de la orden en UTC.</param>
    /// <exception cref="DomainValidationException">Si falta la referencia, el cliente o la moneda.</exception>
    public SalesOrder(string externalRef, Customer customer, string currency, DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(externalRef))
        {
            throw new DomainValidationException("La referencia externa de la orden es obligatoria.");
        }

        ArgumentNullException.ThrowIfNull(customer);

        if (string.IsNullOrWhiteSpace(currency) || currency.Trim().Length != 3)
        {
            throw new DomainValidationException("La moneda debe ser un codigo ISO 4217 de 3 letras.");
        }

        ExternalRef = externalRef.Trim();
        Customer = customer;
        Currency = currency.Trim().ToUpperInvariant();
        CreatedAt = createdAt;
        Status = SalesOrderStatus.Pending;
        Total = 0m;
    }

    /// <summary>Constructor sin parametros requerido por EF Core para materializar la entidad.</summary>
    private SalesOrder()
    {
    }

    /// <summary>Identificador interno de la base de datos.</summary>
    public int Id { get; private set; }

    /// <summary>Referencia de la orden en el ERP.</summary>
    public string ExternalRef { get; private set; } = string.Empty;

    /// <summary>Cliente al que pertenece la orden.</summary>
    public Customer Customer { get; private set; } = null!;

    /// <summary>Estado del ciclo de vida de la orden.</summary>
    public SalesOrderStatus Status { get; private set; }

    /// <summary>Total de la orden en la moneda de la orden.</summary>
    public decimal Total { get; private set; }

    /// <summary>Codigo ISO 4217 de la moneda de la orden.</summary>
    public string Currency { get; private set; } = string.Empty;

    /// <summary>Fecha de emision de la orden en UTC.</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Lineas que componen la orden.</summary>
    public List<SalesOrderLine> Lines { get; private set; } = [];

    /// <summary>
    /// Agrega una linea a la orden y recalcula el total.
    /// </summary>
    /// <param name="product">Producto referenciado por la linea.</param>
    /// <param name="quantity">Cantidad vendida. Debe ser mayor que cero.</param>
    /// <param name="unitPrice">Precio unitario cobrado por el ERP.</param>
    /// <param name="discountPercent">Descuento de la linea, entre 0 y 100.</param>
    /// <exception cref="DomainValidationException">Si la cantidad, el precio o el descuento no son validos.</exception>
    public void AddLine(Product product, int quantity, decimal unitPrice, decimal discountPercent = 0m)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (quantity <= 0)
        {
            throw new DomainValidationException($"La cantidad de la linea de {product.Sku} debe ser mayor que cero.");
        }

        if (unitPrice < 0m)
        {
            throw new DomainValidationException($"El precio de la linea de {product.Sku} no puede ser negativo.");
        }

        if (discountPercent is < 0m or > 100m)
        {
            throw new DomainValidationException($"El descuento de la linea de {product.Sku} debe estar entre 0 y 100.");
        }

        Lines.Add(new SalesOrderLine(this, product, quantity, unitPrice, discountPercent));
        RecalculateTotal();
    }

    /// <summary>
    /// Recalcula el total a partir de las lineas.
    /// El total nunca se recibe del ERP: se deriva, para que no pueda quedar
    /// desactualizado respecto del detalle.
    /// </summary>
    public void RecalculateTotal() =>
        Total = Math.Round(Lines.Sum(line => line.LineTotal), 2, MidpointRounding.AwayFromZero);

    /// <summary>Marca la orden como recibida y persistida correctamente.</summary>
    public void MarkSynced() => Status = SalesOrderStatus.Synced;

    /// <summary>Marca la orden como confirmada tras entregar el acuse de recibo al ERP.</summary>
    public void MarkConfirmed() => Status = SalesOrderStatus.Confirmed;

    /// <summary>Anula la orden.</summary>
    /// <exception cref="BusinessRuleException">Si la orden ya fue confirmada.</exception>
    public void Cancel()
    {
        if (Status is SalesOrderStatus.Confirmed)
        {
            throw new BusinessRuleException("orden-confirmada", $"La orden {ExternalRef} ya fue confirmada y no puede anularse.");
        }

        Status = SalesOrderStatus.Cancelled;
    }
}
