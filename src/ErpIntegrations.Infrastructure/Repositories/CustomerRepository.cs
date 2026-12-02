using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Common;
using ErpIntegrations.Domain.Entities;
using ErpIntegrations.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ErpIntegrations.Infrastructure.Repositories;

/// <summary>
/// Acceso a datos de clientes.
/// </summary>
public sealed class CustomerRepository : ICustomerRepository
{
    private readonly ErpDbContext _dbContext;

    /// <summary>Creates a new instance of the <see cref="CustomerRepository"/> class.</summary>
    /// <param name="dbContext">Contexto de persistencia.</param>
    public CustomerRepository(ErpDbContext dbContext) => _dbContext = dbContext;

    /// <inheritdoc />
    public async Task<PagedResult<Customer>> ListAsync(
        PaginationParameters pagination,
        CancellationToken cancellationToken)
    {
        // AsNoTracking: la lista es de solo lectura, no hace falta trackear las entidades.
        var query = _dbContext.Customers
            .AsNoTracking()
            .OrderBy(customer => customer.Code);

        var total = await query.LongCountAsync(cancellationToken);
        var items = await query
            .Skip(pagination.Skip)
            .Take(pagination.Size)
            .ToListAsync(cancellationToken);

        return new PagedResult<Customer>(items, pagination.Page, pagination.Size, total);
    }

    /// <inheritdoc />
    public Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        _dbContext.Customers.FirstOrDefaultAsync(customer => customer.Id == id, cancellationToken);

    /// <inheritdoc />
    public Task<Customer?> GetByCodeAsync(string code, CancellationToken cancellationToken) =>
        _dbContext.Customers.FirstOrDefaultAsync(customer => customer.Code == code, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken) =>
        _dbContext.Customers.AnyAsync(customer => customer.Code == code, cancellationToken);

    /// <inheritdoc />
    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken) =>
        _dbContext.Customers.AnyAsync(customer => customer.Email == email, cancellationToken);

    /// <inheritdoc />
    public void Add(Customer customer) => _dbContext.Customers.Add(customer);
}
