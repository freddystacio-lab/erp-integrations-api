using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Common;
using ErpIntegrations.Domain.Entities;

namespace ErpIntegrations.UnitTests.Fakes;

/// <summary>
/// Cliente en memoria para los tests de la capa de aplicacion.
/// Se escriben fakes a mano en vez de usar una libreria de mocks: queda claro
/// que comportamiento se esta simulando en cada test.
/// </summary>
public sealed class FakeCustomerRepository : ICustomerRepository
{
    private readonly List<Customer> _customers = [];

    /// <summary>Clientes almacenados en el fake.</summary>
    public IReadOnlyCollection<Customer> Items => _customers;

    /// <inheritdoc />
    public Task<PagedResult<Customer>> ListAsync(
        PaginationParameters pagination,
        CancellationToken cancellationToken)
    {
        var page = _customers
            .OrderBy(customer => customer.Code)
            .Skip(pagination.Skip)
            .Take(pagination.Size)
            .ToList();

        return Task.FromResult(
            new PagedResult<Customer>(page, pagination.Page, pagination.Size, _customers.Count));
    }

    /// <inheritdoc />
    public Task<Customer?> GetByIdAsync(int id, CancellationToken cancellationToken) =>
        Task.FromResult(_customers.FirstOrDefault(customer => customer.Id == id));

    /// <inheritdoc />
    public Task<Customer?> GetByCodeAsync(string code, CancellationToken cancellationToken) =>
        Task.FromResult(_customers.FirstOrDefault(customer => customer.Code == code));

    /// <inheritdoc />
    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken) =>
        Task.FromResult(_customers.Any(customer => customer.Code == code));

    /// <inheritdoc />
    public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken) =>
        Task.FromResult(_customers.Any(customer => customer.Email == email));

    /// <inheritdoc />
    public void Add(Customer customer) => _customers.Add(customer);
}
