using ErpIntegrations.Application.Common;
using ErpIntegrations.Application.Contracts;
using ErpIntegrations.Application.Integrations;
using ErpIntegrations.Application.Mapping;
using ErpIntegrations.Application.Services;
using ErpIntegrations.Domain.Enums;
using ErpIntegrations.UnitTests.Fakes;
using FluentAssertions;
using Xunit;

namespace ErpIntegrations.UnitTests.Services;

/// <summary>
/// Tests del caso de uso central: la sincronizacion de ordenes con el ERP.
/// </summary>
public sealed class OrderSyncServiceTests
{
    [Fact]
    public async Task Sync_ConOrdenNueva_PersisteLaOrdenYEntregaElAcuse()
    {
        var context = new TestContext();
        context.Erp.Customers["CLI-001"] = new ErpCustomerData
        {
            Code = "CLI-001",
            Name = "Comercial Los Andes Ltda.",
            TaxId = "76.123.456-7",
            Email = "contacto@losandes.cl"
        };
        context.Erp.Products["SKU-100"] = new ErpProductData
        {
            Sku = "SKU-100",
            Name = "Servicio mensual",
            ListPrice = 1990m,
            Currency = "CLP"
        };

        var result = await context.Service.SyncOrderAsync(context.CrearRequest(), CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.Value!.ExternalRef.Should().Be("ERP-1001");
        result.Value.Total.Should().Be(5970m);
        result.Value.Acknowledged.Should().BeTrue();
        result.Value.AlreadyProcessed.Should().BeFalse();
        result.Value.Status.Should().Be(nameof(SalesOrderStatus.Confirmed));

        context.Orders.Items.Should().ContainSingle();
        context.Customers.Items.Should().ContainSingle();
        context.Erp.AcknowledgedOrders.Should().ContainSingle().Which.Should().Be("ERP-1001");
        context.Failures.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Sync_ConLaMismaReferencia_NoDuplicaLaOrden()
    {
        var context = new TestContext();
        context.Erp.Customers["CLI-001"] = new ErpCustomerData { Code = "CLI-001", Name = "Comercial Los Andes" };
        context.Erp.Products["SKU-100"] = new ErpProductData
        {
            Sku = "SKU-100",
            Name = "Servicio mensual",
            ListPrice = 1990m,
            Currency = "CLP"
        };

        await context.Service.SyncOrderAsync(context.CrearRequest(), CancellationToken.None);
        var second = await context.Service.SyncOrderAsync(context.CrearRequest(), CancellationToken.None);

        second.Succeeded.Should().BeTrue();
        second.Value!.AlreadyProcessed.Should().BeTrue();
        context.Orders.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task Sync_CuandoElErpNoConoceAlCliente_DevuelveNoProcesableYRegistraElFallo()
    {
        var context = new TestContext();

        var result = await context.Service.SyncOrderAsync(context.CrearRequest(), CancellationToken.None);

        result.Failed.Should().BeTrue();
        result.ErrorCode.Should().Be(ErrorCodes.Unprocessable);
        context.Orders.Items.Should().BeEmpty();
        context.Failures.Items.Should().ContainSingle();
        context.Failures.Items.First().Reason.Should().Contain("cliente-no-encontrado-en-erp");
    }

    [Fact]
    public async Task Sync_CuandoElErpEstaCaido_DevuelveUpstreamUnavailableYRegistraElFallo()
    {
        var context = new TestContext();
        context.Erp.CustomerException = new ErpTransientException("Timeout", 504);

        var result = await context.Service.SyncOrderAsync(context.CrearRequest(), CancellationToken.None);

        result.Failed.Should().BeTrue();
        result.ErrorCode.Should().Be(ErrorCodes.UpstreamUnavailable);
        context.Orders.Items.Should().BeEmpty();
        context.Failures.Items.Should().ContainSingle();
        context.Failures.Items.First().HttpStatusCode.Should().Be(504);
    }

    [Fact]
    public async Task Sync_CuandoElSkuNoExiste_DevuelveNoProcesableYRegistraElFallo()
    {
        var context = new TestContext();
        context.Erp.Customers["CLI-001"] = new ErpCustomerData { Code = "CLI-001", Name = "Comercial Los Andes" };

        var result = await context.Service.SyncOrderAsync(context.CrearRequest(), CancellationToken.None);

        result.Failed.Should().BeTrue();
        result.ErrorCode.Should().Be(ErrorCodes.Unprocessable);
        context.Failures.Items.Should().ContainSingle();
        context.Failures.Items.First().Reason.Should().Contain("sku-no-encontrado-en-erp");
    }

    [Fact]
    public async Task Sync_CuandoFallaElAcuse_LaOrdenQuedaPersistidaYRegistraElFallo()
    {
        var context = new TestContext();
        context.Erp.Customers["CLI-001"] = new ErpCustomerData { Code = "CLI-001", Name = "Comercial Los Andes" };
        context.Erp.Products["SKU-100"] = new ErpProductData
        {
            Sku = "SKU-100",
            Name = "Servicio mensual",
            ListPrice = 1990m,
            Currency = "CLP"
        };
        context.Erp.AcknowledgementException = new ErpTransientException("ERP caido", 503);

        var result = await context.Service.SyncOrderAsync(context.CrearRequest(), CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.Value!.Acknowledged.Should().BeFalse();
        result.Value.Status.Should().Be(nameof(SalesOrderStatus.Synced));
        context.Orders.Items.Should().ContainSingle();
        context.Failures.Items.Should().ContainSingle();
        context.Failures.Items.First().Reason.Should().Contain("acuse-no-entregado");
    }

    [Fact]
    public async Task Sync_CuandoElClienteEstaBloqueado_DevuelveNoProcesable()
    {
        var context = new TestContext();
        context.Erp.Customers["CLI-001"] = new ErpCustomerData
        {
            Code = "CLI-001",
            Name = "Comercial Los Andes",
            IsActive = false
        };

        var result = await context.Service.SyncOrderAsync(context.CrearRequest(), CancellationToken.None);

        result.Failed.Should().BeTrue();
        result.ErrorCode.Should().Be(ErrorCodes.Unprocessable);
        context.Failures.Items.Should().ContainSingle();
    }

    /// <summary>
    /// Estado compartido por los tests: fakes y servicio ya armados.
    /// </summary>
    private sealed class TestContext
    {
        public FakeCustomerRepository Customers { get; } = new();

        public FakeProductRepository Products { get; } = new();

        public FakeSalesOrderRepository Orders { get; } = new();

        public FakeIntegrationFailureRepository Failures { get; } = new();

        public FakeUnitOfWork UnitOfWork { get; } = new();

        public FakeErpClient Erp { get; } = new();

        public OrderSyncService Service { get; }

        public TestContext() =>
            Service = new OrderSyncService(
                Orders,
                Customers,
                Products,
                Failures,
                Erp,
                new ErpOrderMapper(),
                UnitOfWork,
                new FixedTimeProvider(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero)));

        public ErpOrderRequest CrearRequest(string externalRef = "ERP-1001", string sku = "SKU-100") =>
            new()
            {
                OrderNumber = externalRef,
                CustomerCode = "CLI-001",
                Currency = "CLP",
                OrderDate = "2026-11-20T10:00:00Z",
                Items =
                [
                    new ErpOrderLineRequest { Sku = sku, Qty = 3, Price = 1990m }
                ]
            };
    }
}
