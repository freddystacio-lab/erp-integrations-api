using System.Globalization;
using System.Text.Json;
using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Common;
using ErpIntegrations.Application.Contracts;
using ErpIntegrations.Application.Dtos;
using ErpIntegrations.Application.Integrations;
using ErpIntegrations.Application.Mapping;
using ErpIntegrations.Domain.Entities;
using ErpIntegrations.Domain.Enums;
using ErpIntegrations.Domain.Exceptions;

namespace ErpIntegrations.Application.Services;

/// <summary>
/// Sincronizacion de ordenes recibidas desde el ERP.
/// Es el caso de uso central del proyecto: concentra idempotencia, transformacion
/// de datos, tolerancia a fallos y registro de la bitacora.
/// </summary>
public sealed class OrderSyncService : IOrderSyncService
{
    private const string FailureSource = "erp-sync";
    private const int MaxPayloadLength = 8_000;

    private readonly ISalesOrderRepository _orders;
    private readonly ICustomerRepository _customers;
    private readonly IProductRepository _products;
    private readonly IIntegrationFailureRepository _failures;
    private readonly IErpClient _erpClient;
    private readonly IErpOrderMapper _mapper;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates a new instance of the <see cref="OrderSyncService"/> class.</summary>
    /// <param name="orders">Repositorio de ordenes.</param>
    /// <param name="customers">Repositorio de clientes.</param>
    /// <param name="products">Repositorio de productos.</param>
    /// <param name="failures">Repositorio de la bitacora de fallos.</param>
    /// <param name="erpClient">Cliente del ERP.</param>
    /// <param name="mapper">Mapeo del payload del ERP al modelo propio.</param>
    /// <param name="unitOfWork">Unidad de trabajo para confirmar los cambios.</param>
    /// <param name="timeProvider">Proveedor de tiempo, inyectado para poder testear sin depender del reloj.</param>
    public OrderSyncService(
        ISalesOrderRepository orders,
        ICustomerRepository customers,
        IProductRepository products,
        IIntegrationFailureRepository failures,
        IErpClient erpClient,
        IErpOrderMapper mapper,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _orders = orders;
        _customers = customers;
        _products = products;
        _failures = failures;
        _erpClient = erpClient;
        _mapper = mapper;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<OperationResult<SalesOrderResponse>> SyncOrderAsync(
        ErpOrderRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var externalRef = request.OrderNumber?.Trim() ?? string.Empty;

        var payload = SerializePayload(request);

        // 1. Idempotencia: el ERP reenvia la orden cuando no recibe el acuse.
        //    Si ya existe, se devuelve la orden persistida en vez de duplicarla.
        var existing = await _orders.GetByExternalRefAsync(externalRef, cancellationToken);
        if (existing is not null)
        {
            return await FinishAsync(existing, true, payload, cancellationToken);
        }

        // 2. Cliente del ERP. El ERP es el maestro: de el sale el estado real del cliente.
        ErpCustomerData erpCustomer;
        try
        {
            erpCustomer = await _erpClient.GetCustomerAsync(
                request.CustomerCode?.Trim() ?? string.Empty,
                cancellationToken);
        }
        catch (ErpNotFoundException ex)
        {
            await RecordFailureAsync(
                externalRef,
                "cliente-no-encontrado-en-erp",
                ex.Message,
                payload,
                null,
                cancellationToken);

            return OperationResult<SalesOrderResponse>.Failure(
                ErrorCodes.Unprocessable,
                $"El cliente '{request.CustomerCode}' no existe en el ERP.");
        }
        catch (ErpException ex)
        {
            await RecordFailureAsync(
                externalRef,
                "erp-no-disponible",
                ex.Message,
                payload,
                ex.StatusCode,
                cancellationToken);

            return OperationResult<SalesOrderResponse>.Failure(
                ErrorCodes.UpstreamUnavailable,
                "El ERP no esta disponible en este momento. El fallo quedo registrado en la bitacora de integraciones.");
        }

        if (!erpCustomer.IsActive)
        {
            await RecordFailureAsync(
                externalRef,
                "cliente-bloqueado-en-erp",
                $"El cliente {erpCustomer.Code} esta bloqueado en el ERP.",
                payload,
                null,
                cancellationToken);

            return OperationResult<SalesOrderResponse>.Failure(
                ErrorCodes.Unprocessable,
                $"El cliente {erpCustomer.Code} esta bloqueado en el ERP.");
        }

        var now = _timeProvider.GetUtcNow().UtcDateTime;

        // 3. Proyeccion del cliente: se crea si no existe y se actualiza si el ERP cambio sus datos.
        var customer = await _customers.GetByCodeAsync(erpCustomer.Code, cancellationToken);
        if (customer is null)
        {
            customer = new Customer(erpCustomer.Code, erpCustomer.Name, erpCustomer.TaxId, erpCustomer.Email, now);
            _customers.Add(customer);
        }
        else
        {
            customer.UpdateFromErp(erpCustomer.Name, erpCustomer.TaxId, erpCustomer.Email);
        }

        // 4. Proyeccion del catalogo: solo se pregunta al ERP por los SKU que aun no tenemos.
        var productsBySku = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);
        var skus = (request.Items ?? [])
            .Select(item => item.Sku?.Trim())
            .Where(sku => !string.IsNullOrWhiteSpace(sku))
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var sku in skus)
        {
            var product = await _products.GetBySkuAsync(sku!, cancellationToken);
            if (product is not null)
            {
                productsBySku[sku!] = product;
                continue;
            }

            ErpProductData erpProduct;
            try
            {
                erpProduct = await _erpClient.GetProductAsync(sku!, cancellationToken);
            }
            catch (ErpNotFoundException ex)
            {
                await RecordFailureAsync(
                    externalRef,
                    "sku-no-encontrado-en-erp",
                    ex.Message,
                    payload,
                    null,
                    cancellationToken);

                return OperationResult<SalesOrderResponse>.Failure(
                    ErrorCodes.Unprocessable,
                    $"El SKU '{sku}' no existe en el catalogo del ERP.");
            }
            catch (ErpException ex)
            {
                await RecordFailureAsync(
                    externalRef,
                    "erp-no-disponible",
                    ex.Message,
                    payload,
                    ex.StatusCode,
                    cancellationToken);

                return OperationResult<SalesOrderResponse>.Failure(
                    ErrorCodes.UpstreamUnavailable,
                    "El ERP no esta disponible en este momento. El fallo quedo registrado en la bitacora de integraciones.");
            }

            try
            {
                product = new Product(
                    erpProduct.Sku,
                    erpProduct.Name,
                    erpProduct.ListPrice,
                    erpProduct.Currency,
                    erpProduct.IsActive,
                    now);
            }
            catch (DomainValidationException ex)
            {
                await RecordFailureAsync(
                    externalRef,
                    "producto-invalido-en-erp",
                    ex.Message,
                    payload,
                    null,
                    cancellationToken);

                return OperationResult<SalesOrderResponse>.Failure(
                    ErrorCodes.Unprocessable,
                    $"El ERP devuelve datos invalidos para el SKU '{sku}'.");
            }

            _products.Add(product);
            productsBySku[sku!] = product;
        }

        // 5. Transformacion explicita del payload ajeno al modelo propio.
        SalesOrder order;
        try
        {
            order = _mapper.Map(request, customer, productsBySku);
        }
        catch (ErpPayloadMappingException ex)
        {
            await RecordFailureAsync(
                externalRef,
                "payload-invalido",
                ex.Message,
                payload,
                null,
                cancellationToken);

            return OperationResult<SalesOrderResponse>.Failure(ErrorCodes.Unprocessable, ex.Message);
        }

        order.MarkSynced();
        var winner = await _orders.InsertOrGetExistingAsync(order, cancellationToken);
        return await FinishAsync(winner ?? order, winner is not null, payload, cancellationToken);
    }

    private async Task<OperationResult<SalesOrderResponse>> FinishAsync(
        SalesOrder order, bool alreadyProcessed, string? payload, CancellationToken cancellationToken)
    {
        if (order.Status != SalesOrderStatus.Synced)
        {
            return OperationResult<SalesOrderResponse>.Success(
                ToResponse(order, order.Status == SalesOrderStatus.Confirmed, alreadyProcessed));
        }


        // 6. Acuse de recibo al ERP. Si falla, la orden queda persistida y el fallo se registra:
        //    el ERP reenvia la orden y la idempotencia evita el duplicado.
        var acknowledged = false;
        try
        {
            await _erpClient.AcknowledgeOrderAsync(
                order.ExternalRef,
                order.Id.ToString(CultureInfo.InvariantCulture),
                cancellationToken);

            order.MarkConfirmed();
            acknowledged = true;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ErpException ex)
        {
            await RecordFailureAsync(
                order.ExternalRef,
                "acuse-no-entregado",
                ex.Message,
                payload,
                ex.StatusCode,
                cancellationToken);
        }

        return OperationResult<SalesOrderResponse>.Success(ToResponse(order, acknowledged, alreadyProcessed));
    }

    /// <inheritdoc />
    public async Task<OperationResult<SalesOrderResponse>> GetByExternalRefAsync(
        string externalRef,
        CancellationToken cancellationToken)
    {
        var reference = externalRef?.Trim() ?? string.Empty;
        var order = await _orders.GetByExternalRefAsync(reference, cancellationToken);

        return order is null
            ? OperationResult<SalesOrderResponse>.Failure(
                ErrorCodes.NotFound,
                $"No existe una orden con referencia '{reference}'.")
            : OperationResult<SalesOrderResponse>.Success(
                ToResponse(order, order.Status is SalesOrderStatus.Confirmed, alreadyProcessed: true));
    }

    private async Task RecordFailureAsync(
        string externalRef,
        string reason,
        string message,
        string? payload,
        int? statusCode,
        CancellationToken cancellationToken)
    {
        var failure = new IntegrationFailure(
            FailureSource,
            externalRef,
            $"{reason}: {message}",
            payload,
            statusCode,
            _timeProvider.GetUtcNow().UtcDateTime);

        await _failures.RecordAsync(failure, cancellationToken);
    }

    private static string? SerializePayload(ErpOrderRequest request)
    {
        var json = JsonSerializer.Serialize(request);

        // El payload se trunca: la bitacora sirve para diagnosticar, no para archivar
        // documentos completos que pueden pesar megabytes.
        return json.Length > MaxPayloadLength
            ? string.Concat(json.AsSpan(0, MaxPayloadLength), "...")
            : json;
    }

    private static SalesOrderResponse ToResponse(SalesOrder order, bool acknowledged, bool alreadyProcessed) =>
        new(
            order.Id,
            order.ExternalRef,
            order.Customer.Code,
            order.Customer.Name,
            order.Status.ToString(),
            order.Total,
            order.Currency,
            order.CreatedAt,
            acknowledged,
            alreadyProcessed,
            order.Lines
                .Select(line => new SalesOrderLineResponse(
                    line.Product.Sku,
                    line.Product.Name,
                    line.Quantity,
                    line.UnitPrice,
                    line.DiscountPercent,
                    line.LineTotal))
                .ToList());
}
