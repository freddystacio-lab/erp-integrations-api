using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Integrations;

namespace ErpIntegrations.IntegrationTests.Infrastructure;

/// <summary>
/// ERP simulado para los tests de integracion.
/// </summary>
public sealed class FakeErpClient : IErpClient
{
    /// <summary>Creates a new instance of the <see cref="FakeErpClient"/> class.</summary>
    public FakeErpClient()
    {
        Customers["CLI-001"] = new ErpCustomerData
        {
            Code = "CLI-001",
            Name = "Comercial Los Andes Ltda.",
            TaxId = "76.123.456-7",
            Email = "contacto@losandes.cl",
            IsActive = true
        };

        Products["SKU-100"] = new ErpProductData
        {
            Sku = "SKU-100",
            Name = "Servicio mensual de soporte",
            ListPrice = 1990m,
            Currency = "CLP",
            IsActive = true
        };
    }

    /// <summary>Clientes que el ERP simulado conoce.</summary>
    public Dictionary<string, ErpCustomerData> Customers { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Productos que el ERP simulado conoce.</summary>
    public Dictionary<string, ErpProductData> Products { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Error que se lanza al consultar un cliente.</summary>
    public Exception? CustomerException { get; set; }

    /// <summary>Error que se lanza al consultar un producto.</summary>
    public Exception? ProductException { get; set; }

    /// <summary>Error que se lanza al entregar el acuse de recibo.</summary>
    public Exception? AcknowledgementException { get; set; }

    /// <summary>Referencias de las ordenes cuyo acuse se entrego.</summary>
    public List<string> AcknowledgedOrders { get; } = [];

    /// <summary>Restablece el comportamiento por defecto del ERP simulado.</summary>
    public void Reset()
    {
        CustomerException = null;
        ProductException = null;
        AcknowledgementException = null;
        AcknowledgedOrders.Clear();
    }

    /// <inheritdoc />
    public Task<ErpCustomerData> GetCustomerAsync(string customerCode, CancellationToken cancellationToken)
    {
        if (CustomerException is not null)
        {
            throw CustomerException;
        }

        return Customers.TryGetValue(customerCode, out var customer)
            ? Task.FromResult(customer)
            : throw new ErpNotFoundException($"El ERP no tiene el cliente '{customerCode}'.");
    }

    /// <inheritdoc />
    public Task<ErpProductData> GetProductAsync(string sku, CancellationToken cancellationToken)
    {
        if (ProductException is not null)
        {
            throw ProductException;
        }

        return Products.TryGetValue(sku, out var product)
            ? Task.FromResult(product)
            : throw new ErpNotFoundException($"El ERP no tiene el producto '{sku}'.");
    }

    /// <inheritdoc />
    public Task AcknowledgeOrderAsync(
        string externalRef,
        string localOrderId,
        CancellationToken cancellationToken)
    {
        if (AcknowledgementException is not null)
        {
            throw AcknowledgementException;
        }

        AcknowledgedOrders.Add(externalRef);
        return Task.CompletedTask;
    }
}
