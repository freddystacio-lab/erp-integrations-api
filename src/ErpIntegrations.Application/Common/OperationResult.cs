namespace ErpIntegrations.Application.Common;

/// <summary>
/// Resultado de una operacion de aplicacion sin valor de retorno.
/// Evita lanzar excepciones para los errores esperables (no existe, ya existe, etc.)
/// y permite que la API los traduzca a codigos HTTP sin conocer reglas de negocio.
/// </summary>
public sealed class OperationResult
{
    private OperationResult(
        bool succeeded,
        string? errorCode,
        string? message,
        IReadOnlyDictionary<string, string[]>? errors)
    {
        Succeeded = succeeded;
        ErrorCode = errorCode;
        Message = message;
        Errors = errors;
    }

    /// <summary>Indica si la operacion fue exitosa.</summary>
    public bool Succeeded { get; }

    /// <summary>Indica si la operacion fallo.</summary>
    public bool Failed => !Succeeded;

    /// <summary>Codigo de error estable, useful para clientes y trazas.</summary>
    public string? ErrorCode { get; }

    /// <summary>Descripcion legible del error.</summary>
    public string? Message { get; }

    /// <summary>Detalle de errores de validacion por campo, cuando aplica.</summary>
    public IReadOnlyDictionary<string, string[]>? Errors { get; }

    /// <summary>Crea un resultado exitoso.</summary>
    /// <returns>Resultado exitoso.</returns>
    public static OperationResult Success() => new(true, null, null, null);

    /// <summary>Crea un resultado fallido.</summary>
    /// <param name="errorCode">Codigo de error estable.</param>
    /// <param name="message">Descripcion legible del error.</param>
    /// <param name="errors">Detalle de errores por campo, si aplica.</param>
    /// <returns>Resultado fallido.</returns>
    public static OperationResult Failure(
        string errorCode,
        string message,
        IReadOnlyDictionary<string, string[]>? errors = null) =>
        new(false, errorCode, message, errors);
}
