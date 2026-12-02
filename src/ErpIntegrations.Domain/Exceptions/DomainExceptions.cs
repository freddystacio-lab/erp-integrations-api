namespace ErpIntegrations.Domain.Exceptions;

/// <summary>
/// Raiz de los errores controlados del dominio.
/// Se usa para errores de negocio previsibles, no para fallos de infraestructura:
/// esos se resuelven con <see cref="OperationResult"/> o con el manejador global de la API.
/// </summary>
public class DomainException : Exception
{
    /// <summary>Creates a new instance of the <see cref="DomainException"/> class.</summary>
    /// <param name="message">Mensaje legible para logs y respuestas.</param>
    public DomainException(string message)
        : base(message)
    {
    }

    /// <summary>Creates a new instance of the <see cref="DomainException"/> class with an inner exception.</summary>
    /// <param name="message">Mensaje legible para logs y respuestas.</param>
    /// <param name="innerException">Excepcion original que produjo este error.</param>
    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Error de validacion de datos de entrada (codigos vacios, cantidades invalidas, etc.).
/// </summary>
public sealed class DomainValidationException : DomainException
{
    /// <summary>Creates a new instance of the <see cref="DomainValidationException"/> class.</summary>
    /// <param name="message">Descripcion del dato invalido.</param>
    public DomainValidationException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Error por incumplimiento de una regla de negocio (por ejemplo, operar sobre una
/// orden cancelada). Se distingue de la validacion para poder mapearlo a otro codigo HTTP.
/// </summary>
public sealed class BusinessRuleException : DomainException
{
    /// <summary>Creates a new instance of the <see cref="BusinessRuleException"/> class.</summary>
    /// <param name="rule">Identificador de la regla incumplida.</param>
    /// <param name="message">Descripcion del incumplimiento.</param>
    public BusinessRuleException(string rule, string message)
        : base(message)
    {
        Rule = rule;
    }

    /// <summary>Identificador de la regla de negocio incumplida.</summary>
    public string Rule { get; }
}
