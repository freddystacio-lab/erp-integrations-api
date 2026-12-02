using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Integrations;

namespace ErpIntegrations.UnitTests.Fakes;

/// <summary>
/// ERP simulado para los tests de la capa de aplicacion.
/// Cada comportamiento (cliente inexistente, ERP caido, acuse fallido) se configura por separado.
/// </summary>
public sealed class FakeErpClient : IErpClient
{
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

    /// <summary>Cantidad de llamadas a <see cref="GetCustomerAsync"/>.</summary>
    public int CustomerCalls { get; private set; }

    /// <summary>Cantidad de llamadas a <see cref="GetProductAsync"/>.</summary>
    public int ProductCalls { get; private set; }

    /// <inheritdoc />
    public Task<ErpCustomerData> GetCustomerAsync(string customerCode, CancellationToken cancellationToken)
    {
        CustomerCalls++;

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
        ProductCalls++;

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
