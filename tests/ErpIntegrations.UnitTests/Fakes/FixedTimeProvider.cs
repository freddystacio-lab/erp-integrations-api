namespace ErpIntegrations.UnitTests.Fakes;

/// <summary>
/// Reloj fijo para que los tests no dependan de la hora real del servidor.
/// </summary>
public sealed class FixedTimeProvider : TimeProvider
{
    /// <summary>Creates a new instance of the <see cref="FixedTimeProvider"/> class.</summary>
    /// <param name="utcNow">Instante fijo que devolvera el reloj.</param>
    public FixedTimeProvider(DateTimeOffset utcNow) => UtcNow = utcNow;

    /// <summary>Instante fijo que devuelve el reloj.</summary>
    public DateTimeOffset UtcNow { get; }

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => UtcNow;
}
