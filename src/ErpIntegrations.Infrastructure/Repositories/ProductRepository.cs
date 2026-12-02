using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Common;
using ErpIntegrations.Domain.Entities;
using ErpIntegrations.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpIntegrations.Infrastructure.Repositories;

/// <summary>
/// Acceso a datos del catalogo de productos.
/// </summary>
public sealed class ProductRepository : IProductRepository
{
    private readonly ErpDbContext _dbContext;

    /// <summary>Creates a new instance of the <see cref="ProductRepository"/> class.</summary>
    /// <param name="dbContext">Contexto de persistencia.</param>
    public ProductRepository(ErpDbContext dbContext) => _dbContext = dbContext;

    /// <inheritdoc />
    public async Task<PagedResult<Product>> ListAsync(
        PaginationParameters pagination,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Products
            .AsNoTracking()
            .OrderBy(product => product.Sku);

        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .Skip(pagination.Skip)
            .Take(pagination.Size)
            .ToListAsync(cancellationToken);

        return new PagedResult<Product>(items, pagination.Page, pagination.Size, total);
    }

    /// <inheritdoc />
    public Task<Product?> GetBySkuAsync(string sku, CancellationToken cancellationToken) =>
        _dbContext.Products.FirstOrDefaultAsync(product => product.Sku == sku, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExistsBySkuAsync(string sku, CancellationToken cancellationToken) =>
        _dbContext.Products.AnyAsync(product => product.Sku == sku, cancellationToken);

    /// <inheritdoc />
    public void Add(Product product) => _dbContext.Products.Add(product);
}
