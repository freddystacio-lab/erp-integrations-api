using ErpIntegrations.Domain.Entities;
using ErpIntegrations.Domain.Exceptions;
using FluentAssertions;
using Xunit;

namespace ErpIntegrations.UnitTests.Domain;

/// <summary>
/// Tests de las reglas de negocio de la orden de venta.
/// </summary>
public sealed class SalesOrderTests
{
    private static Customer Cliente() => new("CLI-001", "Comercial Los Andes");

    private static Product Producto() => new("SKU-100", "Servicio mensual", 1000m, "CLP");

    [Fact]
    public void AddLine_ConCantidadValida_CalculaElTotalDeLaLinea()
    {
        var order = new SalesOrder("ERP-1001", Cliente(), "CLP", DateTime.UtcNow);

        order.AddLine(Producto(), 3, 1990m);

        order.Lines.Should().ContainSingle();
        order.Lines[0].LineTotal.Should().Be(5970m);
    }

    [Fact]
    public void AddLine_ConCantidadCero_LanzaErrorDeDominio()
    {
        var order = new SalesOrder("ERP-1001", Cliente(), "CLP", DateTime.UtcNow);

        var action = () => order.AddLine(Producto(), 0, 1990m);

        action.Should().Throw<DomainValidationException>().WithMessage("*cantidad*");
    }

    [Fact]
    public void RecalculateTotal_SumaLosTotalesDeTodasLasLineas()
    {
        var order = new SalesOrder("ERP-1001", Cliente(), "CLP", DateTime.UtcNow);
        order.AddLine(Producto(), 2, 1000m);
        order.AddLine(Producto(), 1, 500m, 10m);

        order.RecalculateTotal();

        order.Total.Should().Be(2450m);
    }
}
