using System.Net;
using ErpIntegrations.IntegrationTests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace ErpIntegrations.IntegrationTests.Controllers;

/// <summary>
/// Tests de la plataforma: documentacion de la API y endpoint de salud.
/// </summary>
public sealed class PlatformTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    /// <summary>Creates a new instance of the <see cref="PlatformTests"/> class.</summary>
    /// <param name="factory">Factory con la API en memoria.</param>
    public PlatformTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Swagger_EsAccesibleYDescribeLosEndpoints()
    {
        var response = await _client.GetAsync("/swagger/v1/swagger.json");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var document = await response.Content.ReadAsStringAsync();
        document.Should().Contain("/api/customers");
        document.Should().Contain("/api/products");
        document.Should().Contain("/api/sync/orders");
    }

    [Fact]
    public async Task SwaggerUi_MuestraLaInterfazDeDocumentacion()
    {
        var response = await _client.GetAsync("/swagger/index.html");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Health_Retorna200ConElEstadoDelServicio()
    {
        var response = await _client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var payload = await response.Content.ReadAsStringAsync();
        payload.Should().Contain("ok");
    }
}
