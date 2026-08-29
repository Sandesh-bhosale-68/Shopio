using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shopio.Application.Inventory.Commands.AdjustStock;
using Shopio.Application.Inventory.Queries.GetInventoryList;
using Shopio.Application.Inventory.Queries.GetStockLedger;
using Shopio.Domain.Common;

namespace Shopio.Controllers
{
        
    [ApiController]
    [Route("api/inventory")]
    [Authorize]
    public class InventoryController : ControllerBase
    {
        private readonly IMediator _mediator;
        public InventoryController(IMediator mediator) => _mediator = mediator;

        [HttpGet]
        public async Task<IActionResult> GetInventory([FromQuery] string? search, [FromQuery] bool lowStockOnly = false, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _mediator.Send(new GetInventoryListQuery(search, lowStockOnly, page, pageSize), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(result.Value!));
        }


        [HttpGet("{variantId:guid}/ledger")]
        public async Task<IActionResult> GetLedger(Guid variantId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _mediator.Send(new GetStockLedgerQuery(variantId, page, pageSize), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(result.Value!));
        }


        [HttpPost("{variantId:guid}/adjust")]
        public async Task<IActionResult> AdjustStock(Guid variantId, [FromBody] AdjustStockRequest request, CancellationToken ct)
        {
            var result = await _mediator.Send(new AdjustStockCommand(variantId, request.ChangeQty, request.Reason), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(new { newStockQty = result.Value }, "Stock adjusted."));
        }
    }

    public record AdjustStockRequest(decimal ChangeQty, string? Reason);

}
