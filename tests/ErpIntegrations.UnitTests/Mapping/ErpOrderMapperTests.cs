using ErpIntegrations.Application.Contracts;
using ErpIntegrations.Application.Integrations;
using ErpIntegrations.Application.Mapping;
using ErpIntegrations.Domain.Entities;
using FluentAssertions;
using Xunit;

namespace ErpIntegrations.UnitTests.Mapping;

/// <summary>
/// Tests del mapeo del payload del ERP al modelo propio.
/// </summary>
public sealed class ErpOrderMapperTests
{
    private readonly ErpOrderMapper _mapper = new();

    private static Customer Cliente() => new("CLI-001", "Comercial Los Andes Ltda.");

    private static Product Producto(string sku = "SKU-100") => new(sku, "Servicio mensual", 1000m, "CLP");

    private static ErpOrderRequest CrearRequest(
        string orderNumber = "ERP-1001",
        string currency = "CLP",
        string orderDate = "2026-11-20T10:00:00Z",
        params ErpOrderLineRequest[] items) =>
        new()
        {
            OrderNumber = orderNumber,
            CustomerCode = "CLI-001",
            Currency = currency,
            OrderDate = orderDate,
            Items = [.. items]
        };

    [Fact]
    public void Map_ConUnaLinea_CalculaElTotalDeLaOrden()
    {
        var request = CrearRequest(
            items: new ErpOrderLineRequest { Sku = "SKU-100", Qty = 3, Price = 1990m });

        var order = _mapper.Map(
            request,
            Cliente(),
            new Dictionary<string, Product> { ["SKU-100"] = Producto() });

        order.Total.Should().Be(5970m);
        order.Lines.Should().ContainSingle();
        order.Lines[0].LineTotal.Should().Be(5970m);
        order.ExternalRef.Should().Be("ERP-1001");
        order.Currency.Should().Be("CLP");
    }

    [Fact]
    public void Map_AplicaElDescuentoDeLaLinea()
    {
        var request = CrearRequest(
            items: new ErpOrderLineRequest { Sku = "SKU-100", Qty = 2, Price = 1000m, DiscPct = 10m });

        var order = _mapper.Map(
            request,
            Cliente(),
            new Dictionary<string, Product> { ["SKU-100"] = Producto() });

        order.Lines[0].LineTotal.Should().Be(1800m);
        order.Total.Should().Be(1800m);
    }

    [Fact]
    public void Map_ConFechaNoIso_LanzaErrorDeMapeo()
    {
        var request = CrearRequest(
            orderDate: "20-11-2026",
            items: new ErpOrderLineRequest { Sku = "SKU-100", Qty = 1, Price = 100m });

        var action = () => _mapper.Map(
            request,
            Cliente(),
            new Dictionary<string, Product> { ["SKU-100"] = Producto() });

        action.Should().Throw<ErpPayloadMappingException>().WithMessage("*ISO 8601*");
    }

    [Fact]
    public void Map_ConMonedaInvalida_LanzaErrorDeMapeo()
    {
        var request = CrearRequest(
            currency: "123",
            items: new ErpOrderLineRequest { Sku = "SKU-100", Qty = 1, Price = 100m });

        var action = () => _mapper.Map(
            request,
            Cliente(),
            new Dictionary<string, Product> { ["SKU-100"] = Producto() });

        action.Should().Throw<ErpPayloadMappingException>().WithMessage("*ISO 4217*");
    }

    [Fact]
    public void Map_ConSkuDesconocido_LanzaErrorDeMapeo()
    {
        var request = CrearRequest(
            items: new ErpOrderLineRequest { Sku = "SKU-999", Qty = 1, Price = 100m });

        var action = () => _mapper.Map(
            request,
            Cliente(),
            new Dictionary<string, Product> { ["SKU-100"] = Producto() });

        action.Should().Throw<ErpPayloadMappingException>().WithMessage("*SKU-999*");
    }

    [Fact]
    public void Map_SinLineas_LanzaErrorDeMapeo()
    {
        var request = CrearRequest();

        var action = () => _mapper.Map(request, Cliente(), new Dictionary<string, Product>());

        action.Should().Throw<ErpPayloadMappingException>().WithMessage("*lineas*");
    }

    [Fact]
    public void Map_ConCantidadInvalida_LanzaErrorDeMapeo()
    {
        var request = CrearRequest(
            items: new ErpOrderLineRequest { Sku = "SKU-100", Qty = 0, Price = 100m });

        var action = () => _mapper.Map(
            request,
            Cliente(),
            new Dictionary<string, Product> { ["SKU-100"] = Producto() });

        action.Should().Throw<ErpPayloadMappingException>().WithMessage("*cantidad*");
    }
}
