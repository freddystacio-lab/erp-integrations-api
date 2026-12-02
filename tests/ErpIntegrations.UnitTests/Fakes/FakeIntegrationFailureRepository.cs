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
    public void Add(IntegrationFailure failure) => _failures.Add(failure);

    /// <inheritdoc />
    public Task<IReadOnlyList<IntegrationFailure>> ListAsync(int take, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<IntegrationFailure>>(
            _failures.OrderByDescending(failure => failure.OccurredAt).Take(take).ToList());
}
