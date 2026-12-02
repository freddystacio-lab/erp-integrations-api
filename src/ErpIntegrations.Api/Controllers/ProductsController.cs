using ErpIntegrations.Api.Extensions;
using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Common;
using ErpIntegrations.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace ErpIntegrations.Api.Controllers;

/// <summary>
/// Endpoints del catalogo de productos.
/// </summary>
[ApiController]
[Route("api/products")]
[Produces("application/json")]
[Tags("Productos")]
public sealed class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    /// <summary>Creates a new instance of the <see cref="ProductsController"/> class.</summary>
    /// <param name="productService">Casos de uso de productos.</param>
    public ProductsController(IProductService productService) => _productService = productService;

    /// <summary>
    /// Lista los productos en forma paginada.
    /// </summary>
    /// <param name="page">Pagina solicitada, empezando en 1.</param>
    /// <param name="size">Cantidad de elementos por pagina, con un maximo de 100.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Pagina de productos.</returns>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ProductResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProductResponse>>> GetAll(
        [FromQuery] int page = PaginationParameters.DefaultPage,
        [FromQuery] int size = PaginationParameters.DefaultSize,
        CancellationToken cancellationToken = default)
    {
        var result = await _productService.ListAsync(
            PaginationParameters.Create(page, size),
            cancellationToken);

        return result.Failed ? result.ToProblem(this) : Ok(result.Value);
    }

    /// <summary>
    /// Da de alta un producto.
    /// </summary>
    /// <param name="request">Datos del producto.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Producto creado.</returns>
    /// <response code="400">Los datos no superan la validacion.</response>
    /// <response code="409">Ya existe un producto con ese SKU.</response>
    [HttpPost]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductResponse>> Create(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _productService.CreateAsync(request, cancellationToken);

        if (result.Failed)
        {
            return result.ToProblem(this);
        }

        var product = result.Value!;
        return CreatedAtAction(nameof(GetAll), new { sku = product.Sku }, product);
    }
}
