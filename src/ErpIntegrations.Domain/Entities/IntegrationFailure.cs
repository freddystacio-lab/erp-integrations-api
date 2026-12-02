using ErpIntegrations.Domain.Exceptions;

namespace ErpIntegrations.Domain.Entities;

/// <summary>
/// Registro de un fallo ocurrido durante la integracion con el ERP.
/// Es la bitacora que permite reintentar manualmente lo que fallo y auditar
/// que llego a production desde el ERP.
/// </summary>
public sealed class IntegrationFailure
{
    /// <summary>
    /// Creates a new instance of the <see cref="IntegrationFailure"/> class.
    /// </summary>
    /// <param name="source">Componente que detecto el fallo, por ejemplo <c>erp-sync</c>.</param>
    /// <param name="externalRef">Referencia de la orden en el ERP, o identificador del recurso.</param>
    /// <param name="reason">Causa raiz del fallo, en texto legible.</param>
    /// <param name="payload">Payload recibido o enviado, truncado para no guardarlo completo.</param>
    /// <param name="httpStatusCode">Codigo HTTP de la respuesta fallida, si aplica.</param>
    /// <param name="occurredAt">Momento del fallo en UTC.</param>
    /// <exception cref="DomainValidationException">Si falta el origen o la causa.</exception>
    public IntegrationFailure(
        string source,
        string externalRef,
        string reason,
        string? payload = null,
        int? httpStatusCode = null,
        DateTime? occurredAt = null)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            throw new DomainValidationException("El origen del fallo es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainValidationException("La causa del fallo es obligatoria.");
        }

        Source = source.Trim();
        ExternalRef = externalRef?.Trim() ?? string.Empty;
        Reason = reason.Trim();
        Payload = payload;
        HttpStatusCode = httpStatusCode;
        OccurredAt = occurredAt ?? DateTime.UtcNow;
    }

    /// <summary>Constructor sin parametros requerido por EF Core para materializar la entidad.</summary>
    private IntegrationFailure()
    {
    }

    /// <summary>Identificador interno de la base de datos.</summary>
    public int Id { get; private set; }

    /// <summary>Componente que detecto el fallo.</summary>
    public string Source { get; private set; } = string.Empty;

    /// <summary>Referencia del recurso afectado en el ERP.</summary>
    public string ExternalRef { get; private set; } = string.Empty;

    /// <summary>Causa raiz del fallo.</summary>
    public string Reason { get; private set; } = string.Empty;

    /// <summary>Payload relacionado con el fallo.</summary>
    public string? Payload { get; private set; }

    /// <summary>Codigo HTTP de la respuesta fallida, si aplica.</summary>
    public int? HttpStatusCode { get; private set; }

    /// <summary>Momento del fallo en UTC.</summary>
    public DateTime OccurredAt { get; private set; }
}
