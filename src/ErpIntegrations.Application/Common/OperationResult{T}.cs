namespace ErpIntegrations.Application.Common;

/// <summary>
/// Resultado de una operacion de aplicacion que devuelve un valor.
/// </summary>
/// <typeparam name="T">Tipo del valor produced en el caso exitoso.</typeparam>
public sealed class OperationResult<T>
{
    private OperationResult(
        bool succeeded,
        T? value,
        string? errorCode,
        string? message,
        IReadOnlyDictionary<string, string[]>? errors)
    {
        Succeeded = succeeded;
        Value = value;
        ErrorCode = errorCode;
        Message = message;
        Errors = errors;
    }

    /// <summary>Indica si la operacion fue exitosa.</summary>
    public bool Succeeded { get; }

    /// <summary>Indica si la operacion fallo.</summary>
    public bool Failed => !Succeeded;

    /// <summary>Valor producido cuando la operacion fue exitosa.</summary>
    public T? Value { get; }

    /// <summary>Codigo de error estable, useful para clientes y trazas.</summary>
    public string? ErrorCode { get; }

    /// <summary>Descripcion legible del error.</summary>
    public string? Message { get; }

    /// <summary>Detalle de errores de validacion por campo, cuando aplica.</summary>
    public IReadOnlyDictionary<string, string[]>? Errors { get; }

    /// <summary>Crea un resultado exitoso con su valor.</summary>
    /// <param name="value">Valor producido por la operacion.</param>
    /// <returns>Resultado exitoso.</returns>
    public static OperationResult<T> Success(T value) => new(true, value, null, null, null);

    /// <summary>Crea un resultado fallido.</summary>
    /// <param name="errorCode">Codigo de error estable.</param>
    /// <param name="message">Descripcion legible del error.</param>
    /// <param name="errors">Detalle de errores por campo, si aplica.</param>
    /// <returns>Resultado fallido.</returns>
    public static OperationResult<T> Failure(
        string errorCode,
        string message,
        IReadOnlyDictionary<string, string[]>? errors = null) =>
        new(false, default, errorCode, message, errors);
}
