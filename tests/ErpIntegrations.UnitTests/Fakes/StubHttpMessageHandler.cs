namespace ErpIntegrations.UnitTests.Fakes;

/// <summary>
/// Handler HTTP programable: permite simular la respuesta del ERP en cada intento.
/// </summary>
public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, int, HttpResponseMessage> _responder;

    /// <summary>Creates a new instance of the <see cref="StubHttpMessageHandler"/> class.</summary>
    /// <param name="responder">Funcion que decide la respuesta segun la peticion y el numero de intento.</param>
    public StubHttpMessageHandler(Func<HttpRequestMessage, int, HttpResponseMessage> responder) =>
        _responder = responder;

    /// <summary>Cantidad de peticiones recibidas.</summary>
    public int Calls { get; private set; }

    /// <summary>Ultima peticion recibida, para verificar ruta, metodo y cuerpo.</summary>
    public HttpRequestMessage? LastRequest { get; private set; }

    /// <inheritdoc />
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Calls++;
        LastRequest = request;
        return Task.FromResult(_responder(request, Calls));
    }
}
