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
/// Tests de integracion de los endpoints de clientes.
/// </summary>
public sealed class CustomersControllerTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    /// <summary>Creates a new instance of the <see cref="CustomersControllerTests"/> class.</summary>
    /// <param name="factory">Factory con la API en memoria.</param>
    public CustomersControllerTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task PostCustomer_ConDatosValidos_Retorna201YElClienteQuedaPersistido()
    {
        var code = $"CLI-{Guid.NewGuid():N}"[..12];

        var response = await _client.PostAsJsonAsync(
            "/api/customers",
            new CreateCustomerRequest
            {
                Code = code,
                Name = "Comercial Los Andes Ltda.",
                TaxId = "76.123.456-7",
                Email = "contacto@losandes.cl"
            });

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var created = await response.Content.ReadFromJsonAsync<CustomerResponse>();
        created!.Code.Should().Be(code.ToUpperInvariant());

        var detail = await _client.GetAsync($"/api/customers/{created.Id}");
        detail.StatusCode.Should().Be(HttpStatusCode.OK);

        var fetched = await detail.Content.ReadFromJsonAsync<CustomerResponse>();
        fetched!.Name.Should().Be("Comercial Los Andes Ltda.");
    }

    [Fact]
    public async Task PostCustomer_ConCodigoInvalido_Retorna400ConErroresDeValidacion()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/customers",
            new CreateCustomerRequest { Code = "a", Name = "" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        problem!.Errors.Should().NotBeEmpty();
        problem.Errors.Should().ContainKey("Code");
        problem.Errors.Should().ContainKey("Name");
    }

    [Fact]
    public async Task PostCustomer_ConCodigoDuplicado_Retorna409()
    {
        var code = $"CLI-{Guid.NewGuid():N}"[..12];
        var request = new CreateCustomerRequest { Code = code, Name = "Comercial Los Andes" };

        var first = await _client.PostAsJsonAsync("/api/customers", request);
        first.StatusCode.Should().Be(HttpStatusCode.Created);

        var second = await _client.PostAsJsonAsync("/api/customers", request);

        second.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problem = await second.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Status.Should().Be(409);
        problem.Extensions["errorCode"]?.ToString().Should().Be(ErrorCodes.Conflict);
    }

    [Fact]
    public async Task GetCustomerPorId_CuandoNoExiste_Retorna404ConProblemDetails()
    {
        var response = await _client.GetAsync("/api/customers/999999");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Status.Should().Be(404);
        problem.Title.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetCustomers_DevuelveLaPaginaConLosClientesCreados()
    {
        var code = $"CLI-{Guid.NewGuid():N}"[..12];
        await _client.PostAsJsonAsync(
            "/api/customers",
            new CreateCustomerRequest { Code = code, Name = "Comercial Los Andes" });

        var response = await _client.GetAsync("/api/customers?page=1&size=50");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var page = await response.Content.ReadFromJsonAsync<PagedResult<CustomerResponse>>();
        page!.Items.Should().Contain(customer => customer.Code == code.ToUpperInvariant());
        page.Page.Should().Be(1);
        page.Size.Should().Be(50);
        page.Total.Should().BeGreaterThan(0);
    }
}
