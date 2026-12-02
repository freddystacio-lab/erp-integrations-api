using ErpIntegrations.Api.Extensions;
using ErpIntegrations.Application.Abstractions;
using ErpIntegrations.Application.Contracts;
using ErpIntegrations.Application.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace ErpIntegrations.Api.Controllers;

/// <summary>
/// Endpoints de sincronizacion con el ERP.
/// </summary>
[ApiController]
[Route("api/sync")]
[Produces("application/json")]
[Tags("Sincronizacion ERP")]
public sealed class SyncController : ControllerBase
{
    private readonly IOrderSyncService _orderSyncService;

    /// <summary>Creates a new instance of the <see cref="SyncController"/> class.</summary>
    /// <param name="orderSyncService">Caso de uso de sincronizacion de ordenes.</param>
    public SyncController(IOrderSyncService orderSyncService) => _orderSyncService = orderSyncService;

    /// <summary>
    /// Recibe una orden del ERP, la transforma al modelo propio y la persiste.
    /// </summary>
    /// <remarks>
    /// La operacion es idempotente: si la orden ya fue sincronizada, se devuelve la
    /// existente con 200 en lugar de duplicarla con 201.
    /// </remarks>
    /// <param name="request">Payload de la orden segun el contrato del ERP.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Orden sincronizada.</returns>
    /// <response code="200">La orden ya habia sido sincronizada antes.</response>
    /// <response code="201">La orden se sincronizo por primera vez.</response>
    /// <response code="422">El payload es valido en forma, pero no se puede convertir al modelo propio.</response>
    /// <response code="502">El ERP no esta disponible.</response>
    [HttpPost("orders")]
    [ProducesResponseType(typeof(SalesOrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(SalesOrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<SalesOrderResponse>> SyncOrder(
        [FromBody] ErpOrderRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _orderSyncService.SyncOrderAsync(request, cancellationToken);

        if (result.Failed)
        {
            return result.ToProblem(this);
        }

        var order = result.Value!;

        return order.AlreadyProcessed
            ? Ok(order)
            : CreatedAtAction(nameof(GetByExternalRef), new { externalRef = order.ExternalRef }, order);
    }

    /// <summary>
    /// Consulta el estado de una orden ya sincronizada.
    /// </summary>
    /// <param name="externalRef">Referencia de la orden en el ERP.</param>
    /// <param name="cancellationToken">Token de cancelacion.</param>
    /// <returns>Orden sincronizada.</returns>
    /// <response code="404">No existe una orden con esa referencia.</response>
    [HttpGet("orders/{externalRef}")]
    [ProducesResponseType(typeof(SalesOrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SalesOrderResponse>> GetByExternalRef(
        string externalRef,
        CancellationToken cancellationToken)
    {
        var result = await _orderSyncService.GetByExternalRefAsync(externalRef, cancellationToken);

        return result.Failed ? result.ToProblem(this) : Ok(result.Value);
    }
}
