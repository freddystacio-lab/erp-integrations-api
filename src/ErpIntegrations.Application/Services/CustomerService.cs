using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Common;
using ErpIntegrations.Application.Dtos;
using ErpIntegrations.Domain.Entities;
using ErpIntegrations.Domain.Exceptions;

namespace ErpIntegrations.Application.Services;

/// <summary>
/// Casos de uso de clientes.
/// </summary>
public sealed class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _timeProvider;

    /// <summary>Creates a new instance of the <see cref="CustomerService"/> class.</summary>
    /// <param name="customers">Repositorio de clientes.</param>
    /// <param name="unitOfWork">Unidad de trabajo para confirmar los cambios.</param>
    /// <param name="timeProvider">Proveedor de tiempo, inyectado para poder testear sin depender del reloj.</param>
    public CustomerService(
        ICustomerRepository customers,
        IUnitOfWork unitOfWork,
        TimeProvider timeProvider)
    {
        _customers = customers;
        _unitOfWork = unitOfWork;
        _timeProvider = timeProvider;
    }

    /// <inheritdoc />
    public async Task<OperationResult<PagedResult<CustomerResponse>>> ListAsync(
        PaginationParameters pagination,
        CancellationToken cancellationToken)
    {
        var page = await _customers.ListAsync(pagination, cancellationToken);

        var items = page.Items.Select(ToResponse).ToList();
        return OperationResult<PagedResult<CustomerResponse>>.Success(
            new PagedResult<CustomerResponse>(items, page.Page, page.Size, page.Total));
    }

    /// <inheritdoc />
    public async Task<OperationResult<CustomerResponse>> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var customer = await _customers.GetByIdAsync(id, cancellationToken);

        return customer is null
            ? OperationResult<CustomerResponse>.Failure(
                ErrorCodes.NotFound,
                $"No existe un cliente con id {id}.")
            : OperationResult<CustomerResponse>.Success(ToResponse(customer));
    }

    /// <inheritdoc />
    public async Task<OperationResult<CustomerResponse>> CreateAsync(
        CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var code = request.Code.Trim().ToUpperInvariant();

        if (await _customers.ExistsByCodeAsync(code, cancellationToken))
        {
            return OperationResult<CustomerResponse>.Failure(
                ErrorCodes.Conflict,
                $"Ya existe un cliente con el codigo {code}.");
        }

        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            var email = request.Email.Trim().ToLowerInvariant();
            if (await _customers.ExistsByEmailAsync(email, cancellationToken))
            {
                return OperationResult<CustomerResponse>.Failure(
                    ErrorCodes.Conflict,
                    $"Ya existe un cliente con el correo {email}.");
            }
        }

        try
        {
            var customer = new Customer(
                code,
                request.Name,
                request.TaxId,
                request.Email,
                _timeProvider.GetUtcNow().UtcDateTime);

            _customers.Add(customer);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return OperationResult<CustomerResponse>.Success(ToResponse(customer));
        }
        catch (DomainValidationException ex)
        {
            return OperationResult<CustomerResponse>.Failure(ErrorCodes.Validation, ex.Message);
        }
    }

    private static CustomerResponse ToResponse(Customer customer) =>
        new(customer.Id, customer.Code, customer.Name, customer.TaxId, customer.Email, customer.CreatedAt);
}
