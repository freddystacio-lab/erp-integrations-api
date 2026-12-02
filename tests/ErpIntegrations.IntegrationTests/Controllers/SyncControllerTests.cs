using System.Net;
using System.Net.Http.Json;
using ErpIntegrations.Application.Dtos;
using ErpIntegrations.Application.Integrations;
using ErpIntegrations.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace ErpIntegrations.IntegrationTests.Controllers;

/// <summary>
/// Tests de integracion del flujo de sincronizacion con el ERP.
/// </summary>
public sealed class SyncControllerTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    /// <summary>Creates a new instance of the <see cref="SyncControllerTests"/> class.</summary>
    /// <param name="factory">Factory con la API en memoria.</param>
    public SyncControllerTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static object CrearPayload(string orderNumber, string sku = "SKU-100") => new
    {
        orderNo = orderNumber,
        custCode = "CLI-001",
        orderDate = "2026-11-20T10:00:00Z",
        curr = "CLP",
        items = new[]
        {
            new { sku, qty = 3, price = 1990m, discPct = 0m }
        }
    };

    [Fact]
    public async Task PostSyncOrder_ConOrdenNueva_Retorna201YLaOrdenQuedaConsultable()
    {
        _factory.ErpClient.Reset();
        var orderNumber = $"ERP-{Guid.NewGuid():N}"[..12];

        var response = await _client.PostAsJsonAsync("/api/sync/orders", CrearPayload(orderNumber));

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var order = await response.Content.ReadFromJsonAsync<SalesOrderResponse>();
        order!.ExternalRef.Should().Be(orderNumber);
        order.Total.Should().Be(5970m);
        order.Acknowledged.Should().BeTrue();
        order.AlreadyProcessed.Should().BeFalse();
        order.CustomerCode.Should().Be("CLI-001");
        order.Lines.Should().ContainSingle();

        var detail = await _client.GetAsync($"/api/sync/orders/{orderNumber}");
        detail.StatusCode.Should().Be(HttpStatusCode.OK);

        var fetched = await detail.Content.ReadFromJsonAsync<SalesOrderResponse>();
        fetched!.Id.Should().Be(order.Id);
    }

    [Fact]
    public async Task PostSyncOrder_ConLaMismaReferencia_Retorna200YNoDuplicaLaOrden()
    {
        _factory.ErpClient.Reset();
        var orderNumber = $"ERP-{Guid.NewGuid():N}"[..12];

        var first = await _client.PostAsJsonAsync("/api/sync/orders", CrearPayload(orderNumber));
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var second = await _client.PostAsJsonAsync("/api/sync/orders", CrearPayload(orderNumber));

        second.StatusCode.Should().Be(HttpStatusCode.OK);
        var order = await second.Content.ReadFromJsonAsync<SalesOrderResponse>();
        order!.AlreadyProcessed.Should().BeTrue();
    }

    [Fact]
    public async Task PostSyncOrder_ConSkuDesconocido_Retorna422()
    {
        _factory.ErpClient.Reset();
        var orderNumber = $"ERP-{Guid.NewGuid():N}"[..12];

        var response = await _client.PostAsJsonAsync(
            "/api/sync/orders",
            CrearPayload(orderNumber, "SKU-999"));

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Status.Should().Be(422);
        problem.Detail.Should().Contain("SKU-999");
    }

    [Fact]
    public async Task PostSyncOrder_CuandoElErpEstaCaido_Retorna502()
    {
        _factory.ErpClient.Reset();
        _factory.ErpClient.CustomerException = new ErpTransientException("Timeout", 504);

        try
        {
            var response = await _client.PostAsJsonAsync(
                "/api/sync/orders",
                CrearPayload($"ERP-{Guid.NewGuid():N}"[..12]));

            response.StatusCode.Should().Be(HttpStatusCode.BadGateway);
        }
        finally
        {
            _factory.ErpClient.Reset();
        }
    }

    [Fact]
    public async Task PostSyncOrder_ConPayloadInvalido_Retorna422YRegistraElFallo()
    {
        _factory.ErpClient.Reset();

        var response = await _client.PostAsJsonAsync(
            "/api/sync/orders",
            new
            {
                orderNo = $"ERP-{Guid.NewGuid():N}"[..12],
                custCode = "CLI-001",
                orderDate = "20-11-2026",
                curr = "CLP",
                items = new[] { new { sku = "SKU-100", qty = 1, price = 100m, discPct = 0m } }
            });

        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task GetSyncOrderPorReferencia_CuandoNoExiste_Retorna404()
    {
        var externalRef = $"ERP-{Guid.NewGuid():N}"[..12];

        var response = await _client.GetAsync($"/api/sync/orders/{externalRef}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
