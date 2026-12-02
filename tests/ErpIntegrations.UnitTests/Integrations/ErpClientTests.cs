using System.Net;
using System.Text;
using ErpIntegrations.Application.Integrations;
using ErpIntegrations.Infrastructure.Integrations;
using ErpIntegrations.UnitTests.Fakes;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace ErpIntegrations.UnitTests.Integrations;

/// <summary>
/// Tests del cliente HTTP del ERP: reintentos, backoff y clasificacion de errores.
/// </summary>
public sealed class ErpClientTests
{
    private static ErpClient CrearCliente(StubHttpMessageHandler handler, int maxAttempts = 3) =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("http://erp.local/") },
            Options.Create(new ErpOptions
            {
                BaseUrl = "http://erp.local/",
                MaxAttempts = maxAttempts,
                InitialDelayMilliseconds = 1
            }),
            TimeProvider.System,
            NullLogger<ErpClient>.Instance);

    private static HttpResponseMessage Respuesta(HttpStatusCode statusCode, string body = "{}") =>
        new(statusCode) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task GetCustomer_CuandoElErpFallaDosVeces_ReintentaYTerminaExitoso()
    {
        var handler = new StubHttpMessageHandler((_, attempt) => attempt < 3
            ? Respuesta(HttpStatusCode.InternalServerError, "boom")
            : Respuesta(HttpStatusCode.OK, """{"customerCode":"CLI-001","customerName":"Comercial Los Andes","active":true}"""));

        var client = CrearCliente(handler);

        var result = await client.GetCustomerAsync("CLI-001", CancellationToken.None);

        result.Name.Should().Be("Comercial Los Andes");
        handler.Calls.Should().Be(3);
    }

    [Fact]
    public async Task GetCustomer_CuandoElErpFallaSiempre_LanzaTransientDespuesDeTresIntentos()
    {
        var handler = new StubHttpMessageHandler((_, _) => Respuesta(HttpStatusCode.BadGateway, "sin salida"));

        var client = CrearCliente(handler);

        var action = () => client.GetCustomerAsync("CLI-001", CancellationToken.None);

        await action.Should().ThrowAsync<ErpTransientException>();
        handler.Calls.Should().Be(3);
    }

    [Fact]
    public async Task GetCustomer_CuandoNoExiste_LanzaNotFoundSinReintentar()
    {
        var handler = new StubHttpMessageHandler((_, _) => Respuesta(HttpStatusCode.NotFound, "no existe"));

        var client = CrearCliente(handler);

        var action = () => client.GetCustomerAsync("CLI-999", CancellationToken.None);

        await action.Should().ThrowAsync<ErpNotFoundException>();
        handler.Calls.Should().Be(1);
    }

    [Fact]
    public async Task GetCustomer_CuandoElErpRechazaLaPeticion_NoReintenta()
    {
        var handler = new StubHttpMessageHandler((_, _) => Respuesta(HttpStatusCode.Unauthorized, "sin credencial"));

        var client = CrearCliente(handler);

        var action = () => client.GetCustomerAsync("CLI-001", CancellationToken.None);

        await action.Should().ThrowAsync<ErpRequestException>();
        handler.Calls.Should().Be(1);
    }

    [Fact]
    public async Task AcknowledgeOrder_LlamaAlEndpointDeAcuseDelErp()
    {
        var handler = new StubHttpMessageHandler((_, _) => Respuesta(HttpStatusCode.Accepted));

        var client = CrearCliente(handler);

        await client.AcknowledgeOrderAsync("ERP-1001", "7", CancellationToken.None);

        handler.Calls.Should().Be(1);
        handler.LastRequest!.Method.Should().Be(HttpMethod.Post);
        handler.LastRequest.RequestUri!.ToString().Should().Be("http://erp.local/orders/ERP-1001/ack");
    }
}
