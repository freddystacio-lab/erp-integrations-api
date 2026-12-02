using ErpIntegrations.Application.Abstractions;

namespace ErpIntegrations.UnitTests.Fakes;

/// <summary>
/// Unidad de trabajo en memoria. Solo cuenta las veces que se confirmo una transaccion.
/// </summary>
public sealed class FakeUnitOfWork : IUnitOfWork
{
    /// <summary>Cantidad de llamadas a <see cref="SaveChangesAsync"/>.</summary>
    public int SaveCount { get; private set; }

    /// <inheritdoc />
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.FromResult(1);
    }
}
