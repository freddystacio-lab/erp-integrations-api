using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Common;
using ErpIntegrations.Domain.Entities;

namespace ErpIntegrations.UnitTests.Fakes;

/// <summary>
/// Catalogo en memoria para los tests de la capa de aplicacion.
/// </summary>
public sealed class FakeProductRepository : IProductRepository
{
    private readonly List<Product> _products = [];

    /// <summary>Productos almacenados en el fake.</summary>
    public IReadOnlyCollection<Product> Items => _products;

    /// <inheritdoc />
    public Task<PagedResult<Product>> ListAsync(
        PaginationParameters pagination,
        CancellationToken cancellationToken)
    {
        var page = _products
            .OrderBy(product => product.Sku)
            .Skip(pagination.Skip)
            .Take(pagination.Size)
            .ToList();

        return Task.FromResult(
            new PagedResult<Product>(page, pagination.Page, pagination.Size, _products.Count));
    }

    /// <inheritdoc />
    public Task<Product?> GetBySkuAsync(string sku, CancellationToken cancellationToken) =>
        Task.FromResult(_products.FirstOrDefault(product => product.Sku == sku));

    /// <inheritdoc />
    public Task<bool> ExistsBySkuAsync(string sku, CancellationToken cancellationToken) =>
        Task.FromResult(_products.Any(product => product.Sku == sku));

    /// <inheritdoc />
    public void Add(Product product) => _products.Add(product);
}
