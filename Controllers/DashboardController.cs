using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shopio.Application.Dashboard.Queries.GetDashboardSummary;
using Shopio.Application.Dashboard.Queries.GetRecentSales;
using Shopio.Application.Dashboard.Queries.GetSalesTrend;
using Shopio.Application.Dashboard.Queries.GetTopProducts;
using Shopio.Domain.Common;

namespace Shopio.Controllers
{
  
    [ApiController]
    [Route("api/dashboard")]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DashboardController(IMediator mediator) => _mediator = mediator;

   
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary(CancellationToken ct)
        {
            var result = await _mediator.Send(new GetDashboardSummaryQuery(), ct);
            if (!result.IsSuccess)
                return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));

            return Ok(ApiResponse<DashboardSummaryDto>.Ok(result.Value!));
        }

  
        [HttpGet("sales-trend")]
        public async Task<IActionResult> GetSalesTrend([FromQuery] int days = 7, CancellationToken ct = default)
        {
            var result = await _mediator.Send(new GetSalesTrendQuery(days), ct);
            if (!result.IsSuccess)
                return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));

            return Ok(ApiResponse<List<SalesTrendPointDto>>.Ok(result.Value!));
        }


        [HttpGet("top-products")]
        public async Task<IActionResult> GetTopProducts([FromQuery] int limit = 5, CancellationToken ct = default)
        {
            var result = await _mediator.Send(new GetTopProductsQuery(limit), ct);
            if (!result.IsSuccess)
                return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));

            return Ok(ApiResponse<List<TopProductDto>>.Ok(result.Value!));
        }

        [HttpGet("recent-sales")]
        public async Task<IActionResult> GetRecentSales([FromQuery] int limit = 6, CancellationToken ct = default)
        {
            var result = await _mediator.Send(new GetRecentSalesQuery(limit), ct);
            if (!result.IsSuccess)
                return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));

            return Ok(ApiResponse<List<RecentSaleDto>>.Ok(result.Value!));
        }
    }

}
