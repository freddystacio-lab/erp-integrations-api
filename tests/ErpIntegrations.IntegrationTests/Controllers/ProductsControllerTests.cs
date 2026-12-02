using System.Net;
using System.Net.Http.Json;
using ErpIntegrations.Application.Common;
using ErpIntegrations.Application.Dtos;
using ErpIntegrations.IntegrationTests.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace ErpIntegrations.IntegrationTests.Controllers;

/// <summary>
/// Tests de integracion de los endpoints del catalogo de productos.
/// </summary>
public sealed class ProductsControllerTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    /// <summary>Creates a new instance of the <see cref="ProductsControllerTests"/> class.</summary>
    /// <param name="factory">Factory con la API en memoria.</param>
    public ProductsControllerTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostProduct_ConDatosValidos_Retorna201YElProductoQuedaPersistido()
    {
        var sku = $"SKU-{Guid.NewGuid():N}"[..12];

        var response = await _client.PostAsJsonAsync(
            "/api/products",
            new CreateProductRequest
            {
                Sku = sku,
                Name = "Servicio mensual de soporte",
                UnitPrice = 1990m,
                Currency = "CLP"
            });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await response.Content.ReadFromJsonAsync<ProductResponse>();
        created!.Sku.Should().Be(sku.ToUpperInvariant());
        created.UnitPrice.Should().Be(1990m);
    }

    [Fact]
    public async Task PostProduct_ConPrecioNegativo_Retorna400()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/products",
            new CreateProductRequest
            {
                Sku = $"SKU-{Guid.NewGuid():N}"[..12],
                Name = "Servicio mensual",
                UnitPrice = -1m,
                Currency = "CLP"
            });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem!.Errors.Should().ContainKey("UnitPrice");
    }

    [Fact]
    public async Task PostProduct_ConSkuDuplicado_Retorna409()
    {
        var sku = $"SKU-{Guid.NewGuid():N}"[..12];
        var request = new CreateProductRequest { Sku = sku, Name = "Servicio mensual", Currency = "CLP" };

        var first = await _client.PostAsJsonAsync("/api/products", request);
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var second = await _client.PostAsJsonAsync("/api/products", request);

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task GetProducts_DevuelveLaPaginaConLosProductosCreados()
    {
        var sku = $"SKU-{Guid.NewGuid():N}"[..12];
        await _client.PostAsJsonAsync(
            "/api/products",
            new CreateProductRequest { Sku = sku, Name = "Servicio mensual", Currency = "CLP" });

        var response = await _client.GetAsync("/api/products?page=1&size=50");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var page = await response.Content.ReadFromJsonAsync<PagedResult<ProductResponse>>();
        page!.Items.Should().Contain(product => product.Sku == sku.ToUpperInvariant());
        page.TotalPages.Should().BeGreaterThan(0);
    }
}
