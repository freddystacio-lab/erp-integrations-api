using ErpIntegrations.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace ErpIntegrations.Api.Extensions;

/// <summary>
/// Traduce el resultado de la capa de aplicacion a una respuesta HTTP con ProblemDetails.
/// Es el unico punto donde se decide el codigo de estado, para que los servicios
/// no dependan de HTTP.
/// </summary>
internal static class OperationResultExtensions
{
    /// <summary>
    /// Convierte un resultado fallido en una respuesta ProblemDetails.
    /// </summary>
    /// <param name="result">Resultado fallido de la capa de aplicacion.</param>
    /// <param name="controller">Controlador que produce la respuesta.</param>
    /// <returns>Respuesta con el codigo de estado y el detalle del error.</returns>
    public static ActionResult ToProblem(this OperationResult result, ControllerBase controller) =>
        BuildProblem(result.ErrorCode, result.Message, result.Errors, controller);

    /// <summary>
    /// Convierte un resultado fallido con valor en una respuesta ProblemDetails.
    /// </summary>
    /// <typeparam name="T">Tipo del valor del resultado.</typeparam>
    /// <param name="result">Resultado fallido de la capa de aplicacion.</param>
    /// <param name="controller">Controlador que produce la respuesta.</param>
    /// <returns>Respuesta con el codigo de estado y el detalle del error.</returns>
    public static ActionResult ToProblem<T>(this OperationResult<T> result, ControllerBase controller) =>
        BuildProblem(result.ErrorCode, result.Message, result.Errors, controller);

    private static ActionResult BuildProblem(
        string? errorCode,
        string? message,
        IReadOnlyDictionary<string, string[]>? errors,
        ControllerBase controller)
    {
        var (status, title) = MapStatus(errorCode);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = message,
            Instance = controller.HttpContext.Request.Path
        };

        problem.Extensions["errorCode"] = errorCode;

        if (errors is not null)
        {
            problem.Extensions["errors"] = errors;
        }

        return new ObjectResult(problem) { StatusCode = status };
    }

    private static (int Status, string Title) MapStatus(string? errorCode) =>
        errorCode switch
        {
            ErrorCodes.NotFound => (StatusCodes.Status404NotFound, "No se encontro el recurso solicitado."),
            ErrorCodes.Conflict => (StatusCodes.Status409Conflict, "El recurso ya existe."),
            ErrorCodes.Validation => (StatusCodes.Status400BadRequest, "La solicitud no es valida."),
            ErrorCodes.Unprocessable => (
                StatusCodes.Status422UnprocessableEntity,
                "La solicitud es valida en forma, pero no se pudo procesar con esos datos."),
            ErrorCodes.UpstreamUnavailable => (
                StatusCodes.Status502BadGateway,
                "El ERP no esta disponible en este momento."),
            _ => (StatusCodes.Status400BadRequest, "La solicitud no es valida.")
        };
}
