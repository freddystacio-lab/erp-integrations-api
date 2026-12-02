using ErpIntegrations.Api.Extensions;
using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Common;
using ErpIntegrations.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace ErpIntegrations.Api.Controllers;

/// <summary>
/// Endpoints de clientes.
/// El controlador solo traduce HTTP: toda la regla de negocio vive en la capa de aplicacion.
/// </summary>
[ApiController]
[Route("api/customers")]
[Produces("application/json")]
[Tags("Clientes")]
public sealed class CustomersController : ControllerBase
{
    private readonly ICustomerService _customerService;

    /// <summary>Creates a new instance of the <see cref="CustomersController"/> class.</summary>
    /// <param name="customerService">Casos de uso de clientes.</param>
    public CustomersController(ICustomerService customerService) => _customerService = customerService;

    /// <summary>
    /// Lista los clientes en forma paginada.
    /// </summary>
    /// <param name="page">Pagina solicitada, empezando en 1.</param>
    /// <param name="size">Cantidad de elementos por pagina, con un maximo de 100.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Pagina de clientes.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<CustomerResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<CustomerResponse>>> GetAll(
        [FromQuery] int page = PaginationParameters.DefaultPage,
        [FromQuery] int size = PaginationParameters.DefaultSize,
        CancellationToken cancellationToken = default)
    {
        var result = await _customerService.ListAsync(
            PaginationParameters.Create(page, size),
            cancellationToken);

        return result.Failed ? result.ToProblem(this) : Ok(result.Value);
    }

    /// <summary>
    /// Obtiene un cliente por su identificador.
    /// </summary>
    /// <param name="id">Identificador interno del cliente.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Cliente encontrado.</returns>
    /// <response code="404">No existe un cliente con ese identificador.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await _customerService.GetByIdAsync(id, cancellationToken);

        return result.Failed ? result.ToProblem(this) : Ok(result.Value);
    }

    /// <summary>
    /// Da de alta un cliente.
    /// </summary>
    /// <param name="request">Datos del cliente.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Cliente creado.</returns>
    /// <response code="400">Los datos no superan la validacion.</response>
    /// <response code="409">Ya existe un cliente con el mismo codigo o correo.</response>
    [HttpPost]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerResponse>> Create(
        [FromBody] CreateCustomerRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _customerService.CreateAsync(request, cancellationToken);

        if (result.Failed)
        {
            return result.ToProblem(this);
        }

        var customer = result.Value!;
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
    }
}
