namespace ErpIntegrations.Application.Dtos;

/// <summary>
/// Proyeccion de una orden de venta hacia el cliente de la API.
/// </summary>
/// <param name="Id">Identificador interno de la orden.</param>
/// <param name="ExternalRef">Referencia de la orden en el ERP.</param>
/// <param name="CustomerCode">Codigo del cliente en el ERP.</param>
/// <param name="CustomerName">Nombre del cliente.</param>
/// <param name="Status">Estado del ciclo de vida de la orden.</param>
/// <param name="Total">Total de la orden.</param>
/// <param name="Currency">Moneda de la orden.</param>
/// <param name="CreatedAt">Fecha de emision en UTC.</param>
/// <param name="Acknowledged">Indica si el ERP recibio el acuse de recibo.</param>
/// <param name="AlreadyProcessed">Indica que la orden ya habia sido sincronizada antes (reenvio del ERP).</param>
/// <param name="Lines">Detalle de la orden.</param>
public sealed record SalesOrderResponse(
    int Id,
    string ExternalRef,
    string CustomerCode,
    string CustomerName,
    string Status,
    decimal Total,
    string Currency,
    DateTime CreatedAt,
    bool Acknowledged,
    bool AlreadyProcessed,
    IReadOnlyList<SalesOrderLineResponse> Lines);

/// <summary>
/// Proyeccion de una linea de orden hacia el cliente de la API.
/// </summary>
/// <param name="Sku">Codigo de producto en el ERP.</param>
/// <param name="ProductName">Descripcion del producto.</param>
/// <param name="Quantity">Cantidad vendida.</param>
/// <param name="UnitPrice">Precio unitario cobrado.</param>
/// <param name="DiscountPercent">Descuento aplicado a la linea.</param>
/// <param name="LineTotal">Total neto de la linea.</param>
public sealed record SalesOrderLineResponse(
    string Sku,
    string ProductName,
    int Quantity,
    decimal UnitPrice,
    decimal DiscountPercent,
    decimal LineTotal);
