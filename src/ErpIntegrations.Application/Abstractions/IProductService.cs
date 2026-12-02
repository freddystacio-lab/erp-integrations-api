using ErpIntegrations.Application.Common;
using ErpIntegrations.Application.Dtos;

namespace ErpIntegrations.Application.Abstractions;

/// <summary>
/// Casos de uso del catalogo de productos.
/// </summary>
public interface IProductService
{
    /// <summary>Lista productos en forma paginada.</summary>
    /// <param name="pagination">Parametros de paginado ya normalizados.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Pagina de productos o error de aplicacion.</returns>
    Task<OperationResult<PagedResult<ProductResponse>>> ListAsync(
        PaginationParameters pagination,
        CancellationToken cancellationToken);

    /// <summary>Da de alta un producto.</summary>
    /// <param name="request">Datos del producto a crear.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Producto creado o error de validacion o conflicto.</returns>
    Task<OperationResult<ProductResponse>> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken);
}
