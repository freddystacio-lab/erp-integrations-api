using ErpIntegrations.Application.Common;
using ErpIntegrations.Domain.Entities;

namespace ErpIntegrations.Application.Abstractions;

/// <summary>
/// Puerto de acceso a clientes. La implementacion real usa EF Core.
/// </summary>
public interface ICustomerRepository
{
    /// <summary>Devuelve una pagina de clientes ordenados por codigo.</summary>
    /// <param name="pagination">Parametros de paginado ya normalizados.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Pagina de clientes.</returns>
    Task<PagedResult<Customer>> ListAsync(PaginationParameters pagination, CancellationToken cancellationToken);

    /// <summary>Busca un cliente por su identificador interno.</summary>
    /// <param name="id">Identificador interno del cliente.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>El cliente o <c>null</c> si no existe.</returns>
    Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Busca un cliente por su codigo de ERP.</summary>
    /// <param name="code">Codigo de cliente en el ERP.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>El cliente o <c>null</c> si no existe.</returns>
    Task<Customer?> GetByCodeAsync(string code, CancellationToken cancellationToken);

    /// <summary>Indica si ya existe un cliente con el codigo indicado.</summary>
    /// <param name="code">Codigo de cliente en el ERP.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns><c>true</c> si el codigo ya esta en uso.</returns>
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken);

    /// <summary>Indica si ya existe un cliente con el correo indicado.</summary>
    /// <param name="email">Correo del cliente.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns><c>true</c> si el correo ya esta en uso.</returns>
    Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken);

    /// <summary>Agrega un cliente al contexto de persistencia. No guarda cambios.</summary>
    /// <param name="customer">Cliente a agregar.</param>
    void Add(Customer customer);
}
