using ErpIntegrations.Application.Common;
using ErpIntegrations.Application.Dtos;

namespace ErpIntegrations.Application.Abstractions;

/// <summary>
/// Casos de uso de clientes.
/// </summary>
public interface ICustomerService
{
    /// <summary>Lista clientes en forma paginada.</summary>
    /// <param name="pagination">Parametros de paginado ya normalizados.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Pagina de clientes o error de aplicacion.</returns>
    Task<OperationResult<PagedResult<CustomerResponse>>> ListAsync(
        PaginationParameters pagination,
        CancellationToken cancellationToken);

    /// <summary>Obtiene un cliente por su identificador.</summary>
    /// <param name="id">Identificador interno del cliente.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Cliente encontrado o error <c>not_found</c>.</returns>
    Task<OperationResult<CustomerResponse>> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Da de alta un cliente.</summary>
    /// <param name="request">Datos del cliente a crear.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Cliente creado o error de validacion o conflicto.</returns>
    Task<OperationResult<CustomerResponse>> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken);
}
