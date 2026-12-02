using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ErpIntegrations.Api.ExceptionHandling;

/// <summary>
/// Manejador global de excepciones.
/// Devuelve siempre ProblemDetails y nunca filtra el detalle interno en produccion.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IHostEnvironment _environment;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    /// <summary>Creates a new instance of the <see cref="GlobalExceptionHandler"/> class.</summary>
    /// <param name="environment">Entorno de ejecucion, para decidir si se muestra el detalle.</param>
    /// <param name="logger">Logger de la aplicacion.</param>
    public GlobalExceptionHandler(IHostEnvironment environment, ILogger<GlobalExceptionHandler> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    /// <inheritdoc />
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        _logger.LogError(
            exception,
            "Error no controlado en {Method} {Path}",
            httpContext.Request.Method,
            httpContext.Request.Path);

        var (status, title) = exception is DbUpdateException dbUpdateException && IsUniqueConstraintViolation(dbUpdateException)
            ? (StatusCodes.Status409Conflict, "El recurso ya existe.")
            : (StatusCodes.Status500InternalServerError, "Ocurrio un error inesperado al procesar la solicitud.");

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Instance = httpContext.Request.Path
        };

        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        // El detalle de la excepcion solo se expone en desarrollo: en produccion
        // filtraria nombres de tablas, rutas internas y datos del ERP.
        if (_environment.IsDevelopment())
        {
            problem.Extensions["detail"] = exception.Message;
        }

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);

        return true;
    }

    /// <summary>
    /// Detecta la violacion de una restriccion de unicidad de SQL Server (2601 y 2627),
    /// que en la API se traduce a un 409 y no a un 500.
    /// </summary>
    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException sqlException && sqlException.Number is 2601 or 2627;
}
