namespace ErpIntegrations.Infrastructure.Integrations;

/// <summary>
/// Configuracion de la comunicacion con el ERP.
/// Se completa desde la seccion <c>Erp</c> de <c>appsettings.json</c>.
/// </summary>
public sealed class ErpOptions
{
    /// <summary>Nombre de la seccion de configuracion.</summary>
    public const string SectionName = "Erp";

    /// <summary>URL base del ERP. Debe terminar en barra para que las rutas relativas funcionen.</summary>
    public string BaseUrl { get; set; } = "http://localhost:8080/erp/";

    /// <summary>Clave de API que viaja en la cabecera <c>X-Api-Key</c>. Sin valor real en el repositorio.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Cantidad maxima de intentos, incluido el primero.</summary>
    public int MaxAttempts { get; set; } = 3;

    /// <summary>Espera inicial entre reintentos. El doubling se aplica en cada intento.</summary>
    public int InitialDelayMilliseconds { get; set; } = 200;

    /// <summary>Timeout de cada llamada al ERP.</summary>
    public int TimeoutSeconds { get; set; } = 15;
}
