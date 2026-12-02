using ErpIntegrations.Application.Common;
using ErpIntegrations.Domain.Entities;

namespace ErpIntegrations.Application.Abstractions;

/// <summary>
/// Puerto de acceso al catalogo de productos. La implementacion real usa EF Core.
/// </summary>
public interface IProductRepository
{
    /// <summary>Devuelve una pagina de productos ordenados por SKU.</summary>
    /// <param name="pagination">Parametros de paginado ya normalizados.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Pagina de productos.</returns>
    Task<PagedResult<Product>> ListAsync(PaginationParameters pagination, CancellationToken cancellationToken);

    /// <summary>Busca un producto por su SKU.</summary>
    /// <param name="sku">Codigo de producto en el ERP.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>El producto o <c>null</c> si no existe.</returns>
    Task<Product?> GetBySkuAsync(string sku, CancellationToken cancellationToken);

    /// <summary>Indica si ya existe un producto con el SKU indicado.</summary>
    /// <param name="sku">Codigo de producto en el ERP.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns><c>true</c> si el SKU ya esta en uso.</returns>
    Task<bool> ExistsBySkuAsync(string sku, CancellationToken cancellationToken);

    /// <summary>Agrega un producto al contexto de persistencia. No guarda cambios.</summary>
    /// <param name="product">Producto a agregar.</param>
    void Add(Product product);
}
