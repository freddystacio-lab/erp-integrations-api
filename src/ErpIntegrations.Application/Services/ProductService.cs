using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Common;
using ErpIntegrations.Application.Dtos;
using ErpIntegrations.Domain.Entities;
using ErpIntegrations.Domain.Exceptions;

namespace ErpIntegrations.Application.Services;

/// <summary>
/// Casos de uso del catalogo de productos.
/// </summary>
public sealed class ProductService : IProductService
{
    private readonly IProductRepository _products;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates a new instance of the <see cref="ProductService"/> class.</summary>
    /// <param name="products">Repositorio de productos.</param>
    /// <param name="unitOfWork">Unidad de trabajo para confirmar los cambios.</param>
    /// <param name="timeProvider">Proveedor de tiempo, inyectado para poder testear sin depender del reloj.</param>
    public ProductService(
        IProductRepository products,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _products = products;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<OperationResult<PagedResult<ProductResponse>>> ListAsync(
        PaginationParameters pagination,
        CancellationToken cancellationToken)
    {
        var page = await _products.ListAsync(pagination, cancellationToken);

        var items = page.Items.Select(ToResponse).ToList();
        return OperationResult<PagedResult<ProductResponse>>.Success(
            new PagedResult<ProductResponse>(items, page.Page, page.Size, page.Total));
    }

    /// <inheritdoc />
    public async Task<OperationResult<ProductResponse>> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var sku = request.Sku.Trim().ToUpperInvariant();

        if (await _products.ExistsBySkuAsync(sku, cancellationToken))
        {
            return OperationResult<ProductResponse>.Failure(
                ErrorCodes.Conflict,
                $"Ya existe un producto con el SKU {sku}.");
        }

        try
        {
            var product = new Product(
                sku,
                request.Name,
                request.UnitPrice,
                request.Currency,
                request.IsActive,
                _timeProvider.GetUtcNow().UtcDateTime);

            _products.Add(product);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return OperationResult<ProductResponse>.Success(ToResponse(product));
        }
        catch (DomainValidationException ex)
        {
            return OperationResult<ProductResponse>.Failure(ErrorCodes.Validation, ex.Message);
        }
    }

    private static ProductResponse ToResponse(Product product) =>
        new(
            product.Id,
            product.Sku,
            product.Name,
            product.UnitPrice,
            product.Currency,
            product.IsActive,
            product.CreatedAt);
}
