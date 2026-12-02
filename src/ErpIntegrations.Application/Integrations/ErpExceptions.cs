namespace ErpIntegrations.Application.Integrations;

/// <summary>
/// Raiz de los errores devueltos por el ERP.
/// </summary>
public class ErpException : Exception
{
    /// <summary>Creates a new instance of the <see cref="ErpException"/> class.</summary>
    /// <param name="message">Descripcion del error.</param>
    /// <param name="statusCode">Codigo HTTP devuelto por el ERP, si lo hubo.</param>
    public ErpException(string message, int? statusCode = null)
        : base(message)
    {
        StatusCode = statusCode;
    }

    /// <summary>Creates a new instance of the <see cref="ErpException"/> class with an inner exception.</summary>
    /// <param name="message">Descripcion del error.</param>
    /// <param name="innerException">Excepcion original.</param>
    /// <param name="statusCode">Codigo HTTP devuelto por el ERP, si lo hubo.</param>
    public ErpException(string message, Exception innerException, int? statusCode = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }

    /// <summary>Codigo HTTP devuelto por el ERP, si lo hubo.</summary>
    public int? StatusCode { get; }
}

/// <summary>
/// Fallo transitorio del ERP: timeouts, 5xx o problemas de red.
/// Es el unico tipo de error que justifica reintentar.
/// </summary>
public sealed class ErpTransientException : ErpException
{
    /// <summary>Creates a new instance of the <see cref="ErpTransientException"/> class.</summary>
    /// <param name="message">Descripcion del error.</param>
    /// <param name="statusCode">Codigo HTTP devuelto por el ERP, si lo hubo.</param>
    public ErpTransientException(string message, int? statusCode = null)
        : base(message, statusCode)
    {
    }

    /// <summary>Creates a new instance of the <see cref="ErpTransientException"/> class with an inner exception.</summary>
    /// <param name="message">Descripcion del error.</param>
    /// <param name="innerException">Excepcion original.</param>
    /// <param name="statusCode">Codigo HTTP devuelto por el ERP, si lo hubo.</param>
    public ErpTransientException(string message, Exception innerException, int? statusCode = null)
        : base(message, innerException, statusCode)
    {
    }
}

/// <summary>
/// El ERP respondio correctamente pero el recurso no existe.
/// No se reintenta: reintentar un 404 solo gasta cuota.
/// </summary>
public sealed class ErpNotFoundException : ErpException
{
    /// <summary>Creates a new instance of the <see cref="ErpNotFoundException"/> class.</summary>
    /// <param name="message">Descripcion del error.</param>
    /// <param name="statusCode">Codigo HTTP devuelto por el ERP, si lo hubo.</param>
    public ErpNotFoundException(string message, int? statusCode = null)
        : base(message, statusCode)
    {
    }
}

/// <summary>
/// El ERP rechazo la peticion (4xx distinto de 404): la peticion es incorrecta
/// o falta autorizacion. No tiene sentido reintentar porque la respuesta sera la misma.
/// </summary>
public sealed class ErpRequestException : ErpException
{
    /// <summary>Creates a new instance of the <see cref="ErpRequestException"/> class.</summary>
    /// <param name="message">Descripcion del error.</param>
    /// <param name="statusCode">Codigo HTTP devuelto por el ERP, si lo hubo.</param>
    public ErpRequestException(string message, int? statusCode = null)
        : base(message, statusCode)
    {
    }
}

/// <summary>
/// El payload del ERP no se puede convertir al modelo propio.
/// Es un error de datos del emisor, no un problema de infraestructura.
/// </summary>
public sealed class ErpPayloadMappingException : Exception
{
    /// <summary>Creates a new instance of the <see cref="ErpPayloadMappingException"/> class.</summary>
    /// <param name="message">Descripcion del dato que no se pudo mapear.</param>
    public ErpPayloadMappingException(string message)
        : base(message)
    {
    }

    /// <summary>Creates a new instance of the <see cref="ErpPayloadMappingException"/> class with an inner exception.</summary>
    /// <param name="message">Descripcion del dato que no se pudo mapear.</param>
    /// <param name="innerException">Excepcion original.</param>
    public ErpPayloadMappingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
