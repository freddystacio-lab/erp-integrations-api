using ErpIntegrations.Application.Common;
using ErpIntegrations.Application.Dtos;
using ErpIntegrations.Application.Services;
using ErpIntegrations.UnitTests.Fakes;
using FluentAssertions;
using Xunit;

namespace ErpIntegrations.UnitTests.Services;

/// <summary>
/// Tests de los casos de uso del catalogo de productos.
/// </summary>
public sealed class ProductServiceTests
{
    private readonly FakeProductRepository _products = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private ProductService CrearServicio() =>
        new(
            _products,
            _unitOfWork,
            new FixedTimeProvider(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero)));

    [Fact]
    public async Task Create_ConSkuNuevo_PersisteElProductoYNormalizaElSku()
    {
        var service = CrearServicio();
        var request = new CreateProductRequest
        {
            Sku = "sku-100",
            Name = "Servicio mensual",
            UnitPrice = 1990m,
            Currency = "CLP"
        };

        var result = await service.CreateAsync(request, CancellationToken.None);

        result.Succeeded.Should().BeTrue();
        result.Value!.Sku.Should().Be("SKU-100");
        result.Value.UnitPrice.Should().Be(1990m);
        _products.Items.Should().ContainSingle();
        _unitOfWork.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Create_ConSkuDuplicado_DevuelveConflictoYNoGuarda()
    {
        var service = CrearServicio();
        await service.CreateAsync(
            new CreateProductRequest { Sku = "SKU-100", Name = "Servicio mensual", Currency = "CLP" },
            CancellationToken.None);

        var result = await service.CreateAsync(
            new CreateProductRequest { Sku = "sku-100", Name = "Otro servicio", Currency = "CLP" },
            CancellationToken.None);

        result.Failed.Should().BeTrue();
        result.ErrorCode.Should().Be(ErrorCodes.Conflict);
        _products.Items.Should().ContainSingle();
    }

    [Fact]
    public async Task Create_ConPrecioNegativo_DevuelveErrorDeValidacion()
    {
        var service = CrearServicio();
        var request = new CreateProductRequest
        {
            Sku = "SKU-100",
            Name = "Servicio mensual",
            UnitPrice = -10m,
            Currency = "CLP"
        };

        var result = await service.CreateAsync(request, CancellationToken.None);

        result.Failed.Should().BeTrue();
        result.ErrorCode.Should().Be(ErrorCodes.Validation);
        _products.Items.Should().BeEmpty();
    }
}
