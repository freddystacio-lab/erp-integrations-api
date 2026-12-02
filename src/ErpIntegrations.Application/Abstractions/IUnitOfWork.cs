namespace ErpIntegrations.Application.Abstractions;

/// <summary>
/// Unidad de trabajo: agrupa los cambios de una operacion en una sola transaccion.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Persiste los cambios pendientes.</summary>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Cantidad de entidades afectadas.</returns>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
