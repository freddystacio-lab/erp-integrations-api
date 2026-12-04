using ErpIntegrations.Domain.Entities;

namespace ErpIntegrations.Application.Abstractions;

/// <summary>
/// Puerto de acceso a la bitacora de fallos de integracion.
/// </summary>
public interface IIntegrationFailureRepository
{
    /// <summary>Guarda solo el fallo en una unidad de trabajo independiente.</summary>
    /// <param name="failure">Fallo a registrar.</param>
    Task RecordAsync(IntegrationFailure failure, CancellationToken cancellationToken);

    /// <summary>Devuelve los fallos mas recientes, del mas nuevo al mas antiguo.</summary>
    /// <param name="take">Cantidad maxima de fallos a devolver.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Lista de fallos recientes.</returns>
    Task<IReadOnlyList<IntegrationFailure>> ListAsync(int take, CancellationToken cancellationToken);
}
