using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Integrations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ErpIntegrations.Infrastructure.Integrations;

/// <summary>
/// Cliente HTTP del ERP.
/// Concentra el manejo de errores de red y la politica de reintentos con backoff exponencial:
/// un 5xx o un timeout se reintenta, un 404 no se reintenta nunca.
/// </summary>
public sealed class ErpClient : IErpClient
{
    private const int MaxBodyLength = 500;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly ErpOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ErpClient> _logger;

    /// <summary>Creates a new instance of the <see cref="ErpClient"/> class.</summary>
    /// <param name="httpClient">Cliente HTTP configurado por el contenedor de inyeccion.</param>
    /// <param name="options">Configuracion de la integracion.</param>
    /// <param name="timeProvider">Proveedor de tiempo, inyectado para poder testear sin depender del reloj.</param>
    /// <param name="logger">Logger para dejar rastro de los reintentos.</param>
    public ErpClient(
        HttpClient httpClient,
        IOptions<ErpOptions> options,
        TimeProvider timeProvider,
        ILogger<ErpClient> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ErpCustomerData> GetCustomerAsync(string customerCode, CancellationToken cancellationToken)
    {
        var code = customerCode.Trim();

        return await ExecuteWithRetryAsync(
            async () =>
            {
                using var response = await SendAsync(
                    HttpMethod.Get,
                    $"customers/{Uri.EscapeDataString(code)}",
                    null,
                    cancellationToken);

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    throw new ErpNotFoundException(
                        $"El ERP no tiene el cliente '{code}'.",
                        (int)response.StatusCode);
                }

                await EnsureSuccessAsync(response, $"cliente {code}", cancellationToken);
                return await ReadAsync<ErpCustomerData>(response, $"cliente {code}", cancellationToken);
            },
            $"lectura del cliente {code}",
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task<ErpProductData> GetProductAsync(string sku, CancellationToken cancellationToken)
    {
        var code = sku.Trim();

        return await ExecuteWithRetryAsync(
            async () =>
            {
                using var response = await SendAsync(
                    HttpMethod.Get,
                    $"products/{Uri.EscapeDataString(code)}",
                    null,
                    cancellationToken);

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    throw new ErpNotFoundException(
                        $"El ERP no tiene el producto '{code}'.",
                        (int)response.StatusCode);
                }

                await EnsureSuccessAsync(response, $"producto {code}", cancellationToken);
                return await ReadAsync<ErpProductData>(response, $"producto {code}", cancellationToken);
            },
            $"lectura del producto {code}",
            cancellationToken);
    }

    /// <inheritdoc />
    public async Task AcknowledgeOrderAsync(
        string externalRef,
        string localOrderId,
        CancellationToken cancellationToken)
    {
        var reference = externalRef.Trim();
        var acknowledgement = new ErpAcknowledgement(
            reference,
            localOrderId,
            _timeProvider.GetUtcNow().UtcDateTime);

        await ExecuteWithRetryAsync(
            async () =>
            {
                using var response = await SendAsync(
                    HttpMethod.Post,
                    $"orders/{Uri.EscapeDataString(reference)}/ack",
                    acknowledgement,
                    cancellationToken);

                if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    throw new ErpNotFoundException(
                        $"El ERP no conoce la orden '{reference}'.",
                        (int)response.StatusCode);
                }

                await EnsureSuccessAsync(response, $"acuse de la orden {reference}", cancellationToken);
                return true;
            },
            $"acuse de la orden {reference}",
            cancellationToken);
    }

    /// <summary>
    /// Ejecuta una operacion contra el ERP reintentando los fallos transitorios.
    /// El retraso entre intentos crece de forma exponencial: 200 ms, 400 ms, 800 ms...
    /// </summary>
    /// <typeparam name="T">Tipo de resultado de la operacion.</typeparam>
    /// <param name="operation">Operacion a ejecutar.</param>
    /// <param name="operationName">Nombre de la operacion, para los logs.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Resultado de la operacion.</returns>
    /// <exception cref="ErpTransientException">Si se agotan los intentos con fallos transitorios.</exception>
    private async Task<T> ExecuteWithRetryAsync<T>(
        Func<Task<T>> operation,
        string operationName,
        CancellationToken cancellationToken)
    {
        var maxAttempts = Math.Max(1, _options.MaxAttempts);

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                return await operation();
            }
            catch (ErpTransientException ex) when (attempt < maxAttempts)
            {
                var delay = TimeSpan.FromMilliseconds(
                    _options.InitialDelayMilliseconds * Math.Pow(2, attempt - 1));

                _logger.LogWarning(
                    ex,
                    "Fallo transitorio del ERP en {Operation}. Reintento {Attempt}/{MaxAttempts} en {DelayMs} ms.",
                    operationName,
                    attempt,
                    maxAttempts,
                    delay.TotalMilliseconds);

                await Task.Delay(delay, _timeProvider, cancellationToken);
            }
        }

        // Se llega aqui solo si el ultimo intento lanzo una excepcion no reintentable
        // que el filtro anterior no capturo; en ese caso la excepcion ya subio.
        throw new ErpTransientException($"El ERP fallo despues de {maxAttempts} intentos en la {operationName}.");
    }

    /// <summary>
    /// Envia la peticion HTTP traduciendo los errores de red y de timeout a excepciones
    /// de la capa de aplicacion.
    /// </summary>
    private async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        object? payload,
        CancellationToken cancellationToken)
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);

            if (payload is not null)
            {
                request.Content = JsonContent.Create(payload, options: JsonOptions);
            }

            if (!string.IsNullOrWhiteSpace(_options.ApiKey))
            {
                request.Headers.TryAddWithoutValidation("X-Api-Key", _options.ApiKey);
            }

            return await _httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new ErpTransientException($"Error de red al llamar al ERP: {ex.Message}", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ErpTransientException("Se agoto el tiempo de espera de la llamada al ERP.", ex);
        }
    }

    /// <summary>
    /// Traduce una respuesta no exitosa al tipo de excepcion correcto:
    /// 5xx es transitorio y se reintenta, el resto no se reintenta.
    /// </summary>
    private static async Task EnsureSuccessAsync(
        HttpResponseMessage response,
        string resource,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var status = (int)response.StatusCode;
        var detail = Truncate(body);

        if (status >= 500)
        {
            throw new ErpTransientException(
                $"El ERP respondio {status} al consultar {resource}. {detail}",
                status);
        }

        throw new ErpRequestException(
            $"El ERP respondio {status} al consultar {resource}. {detail}",
            status);
    }

    /// <summary>
    /// Lee el cuerpo de la respuesta y lo deserializa al modelo de la integracion.
    /// </summary>
    private static async Task<T> ReadAsync<T>(
        HttpResponseMessage response,
        string resource,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        try
        {
            return JsonSerializer.Deserialize<T>(body, JsonOptions)
                ?? throw new ErpTransientException($"El ERP devolvio una respuesta vacia para {resource}.");
        }
        catch (JsonException ex)
        {
            throw new ErpTransientException($"El ERP devolvio un JSON no valido para {resource}.", ex);
        }
    }

    private static string Truncate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var singleLine = value.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return singleLine.Length <= MaxBodyLength
            ? singleLine
            : string.Concat(singleLine.AsSpan(0, MaxBodyLength), "...");
    }

    /// <summary>
    /// Cuerpo del acuse de recibo que recibe el ERP.
    /// </summary>
    private sealed record ErpAcknowledgement(string ExternalRef, string LocalOrderId, DateTime ReceivedAt);
}
