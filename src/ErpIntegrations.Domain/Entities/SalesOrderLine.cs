using ErpIntegrations.Domain.Exceptions;

namespace ErpIntegrations.Domain.Entities;

/// <summary>
/// Linea de detalle de una orden de venta.
/// El total de la linea se calcula en el dominio para que el precio cobrado
/// y el descuento aplicado queden auditados en un solo lugar.
/// </summary>
public sealed class SalesOrderLine
{
    /// <summary>
    /// Creates a new instance of the <see cref="SalesOrderLine"/> class.
    /// </summary>
    /// <param name="salesOrder">Orden a la que pertenece la linea.</param>
    /// <param name="product">Producto vendido.</param>
    /// <param name="quantity">Cantidad vendida.</param>
    /// <param name="unitPrice">Precio unitario cobrado por el ERP.</param>
    /// <param name="discountPercent">Descuento aplicado a la linea, entre 0 y 100.</param>
    /// <exception cref="DomainValidationException">Si la cantidad, el precio o el descuento no son validos.</exception>
    public SalesOrderLine(SalesOrder salesOrder, Product product, int quantity, decimal unitPrice, decimal discountPercent)
    {
        ArgumentNullException.ThrowIfNull(salesOrder);
        ArgumentNullException.ThrowIfNull(product);

        if (quantity <= 0)
        {
            throw new DomainValidationException("La cantidad de la linea debe ser mayor que cero.");
        }

        if (unitPrice < 0m)
        {
            throw new DomainValidationException("El precio de la linea no puede ser negativo.");
        }

        if (discountPercent is < 0m or > 100m)
        {
            throw new DomainValidationException("El descuento de la linea debe estar entre 0 y 100.");
        }

        SalesOrder = salesOrder;
        Product = product;
        Quantity = quantity;
        UnitPrice = unitPrice;
        DiscountPercent = discountPercent;
        LineTotal = CalculateLineTotal(quantity, unitPrice, discountPercent);
    }

    /// <summary>Constructor sin parametros requerido por EF Core para materializar la entidad.</summary>
    private SalesOrderLine()
    {
    }

    /// <summary>Identificador interno de la base de datos.</summary>
    public int Id { get; private set; }

    /// <summary>Orden a la que pertenece la linea.</summary>
    public SalesOrder SalesOrder { get; private set; } = null!;

    /// <summary>Producto vendido.</summary>
    public Product Product { get; private set; } = null!;

    /// <summary>Cantidad vendida.</summary>
    public int Quantity { get; private set; }

    /// <summary>Precio unitario cobrado por el ERP.</summary>
    public decimal UnitPrice { get; private set; }

    /// <summary>Descuento aplicado a la linea, entre 0 y 100.</summary>
    public decimal DiscountPercent { get; private set; }

    /// <summary>Total de la linea ya neto de descuento.</summary>
    public decimal LineTotal { get; private set; }

    /// <summary>
    /// Calcula el total neto de una linea.
    /// El redondeo va hacia arriba en los empates porque el ERP redondea asi:
    /// usar el mismo criterio evita diferencias de un peso al comparar sistemas.
    /// </summary>
    /// <param name="quantity">Cantidad vendida.</param>
    /// <param name="unitPrice">Precio unitario sin descuento.</param>
    /// <param name="discountPercent">Descuento de la linea, entre 0 y 100.</param>
    /// <returns>Total neto de la linea, con dos decimales.</returns>
    public static decimal CalculateLineTotal(int quantity, decimal unitPrice, decimal discountPercent)
    {
        var bruto = quantity * unitPrice;
        var neto = bruto * (1m - (discountPercent / 100m));
        return Math.Round(neto, 2, MidpointRounding.AwayFromZero);
    }
}
