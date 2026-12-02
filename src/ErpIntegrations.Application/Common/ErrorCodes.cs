namespace ErpIntegrations.Application.Common;

/// <summary>
/// Catalogo de codigos de error de la capa de aplicacion.
/// La API los traduce a codigos HTTP; asi los servicios no conocen HTTP.
/// </summary>
public static class ErrorCodes
{
    /// <summary>Los datos de entrada no cumplen las reglas de validacion.</summary>
    public const string Validation = "validation_error";

    /// <summary>El recurso solicitado no existe.</summary>
    public const string NotFound = "not_found";

    /// <summary>El recurso ya existe y el alta seria un duplicado.</summary>
    public const string Conflict = "conflict";

    /// <summary>El payload es valido en forma, pero no se puede convertir al modelo propio.</summary>
    public const string Unprocessable = "unprocessable_entity";

    /// <summary>El ERP no esta disponible o respondio con un error transitorio.</summary>
    public const string UpstreamUnavailable = "upstream_unavailable";
}
