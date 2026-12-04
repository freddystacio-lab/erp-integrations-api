using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Domain.Entities;

namespace ErpIntegrations.UnitTests.Fakes;

/// <summary>
/// Bitacora de fallos en memoria para los tests de la capa de aplicacion.
/// </summary>
public sealed class FakeIntegrationFailureRepository : IIntegrationFailureRepository
{
    private readonly List<IntegrationFailure> _failures = [];

    /// <summary>Fallos registrados en el fake.</summary>
    public IReadOnlyCollection<IntegrationFailure> Items => _failures;

    /// <inheritdoc />
    public Task RecordAsync(IntegrationFailure failure, CancellationToken cancellationToken)
    {
        _failures.Add(failure);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<IntegrationFailure>> ListAsync(int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<IntegrationFailure>>(
            _failures.OrderByDescending(failure => failure.OccurredAt).Take(take).ToList());
}
