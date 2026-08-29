using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shopio.Application.Pos.Commands.CreateSale;
using Shopio.Application.Pos.Queries.GetPaymentMethods;
using Shopio.Application.Pos.Queries.SearchCustomers;
using Shopio.Application.Pos.Queries.SearchProducts;
using Shopio.Domain.Common;

namespace Shopio.Controllers
{

    [ApiController]
    [Route("api/pos")]
    [Authorize]
    public class PosController : ControllerBase
    {
        private readonly IMediator _mediator;

        public PosController(IMediator mediator) => _mediator = mediator;

        [HttpGet("products/search")]
        public async Task<IActionResult> SearchProducts([FromQuery] string q = "", [FromQuery] int limit = 12, CancellationToken ct = default)
        {
            var result = await _mediator.Send(new SearchProductsQuery(q, limit), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<List<ProductSearchResultDto>>.Ok(result.Value!));
        }


        [HttpGet("customers/search")]
        public async Task<IActionResult> SearchCustomers([FromQuery] string q = "", [FromQuery] int limit = 8, CancellationToken ct = default)
        {
            var result = await _mediator.Send(new SearchCustomersQuery(q, limit), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<List<CustomerSearchResultDto>>.Ok(result.Value!));
        }


        [HttpGet("payment-methods")]
        public async Task<IActionResult> GetPaymentMethods(CancellationToken ct)
        {
            var result = await _mediator.Send(new GetPaymentMethodsQuery(), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<List<PaymentMethodDto>>.Ok(result.Value!));
        }


        [HttpPost("sales")]
        public async Task<IActionResult> CreateSale([FromBody] CreateSaleRequest request, CancellationToken ct)
        {
            var command = new CreateSaleCommand(
                request.CustomerId,
                request.NewCustomerName,
                request.NewCustomerMobile,
                request.Items.Select(i => new SaleCartItem(i.ProductVariantId, i.Quantity)).ToList(),
                request.DiscountAmount,
                request.TaxAmount,
                request.PaymentMethodCode,
                request.AmountTendered,
                HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");

            var result = await _mediator.Send(command, ct);

            if (!result.IsSuccess)
                return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));

            return Ok(ApiResponse<CreateSaleResult>.Ok(result.Value!, "Sale completed."));
        }
    }

    public record CreateSaleItemRequest(Guid ProductVariantId, decimal Quantity);

    public record CreateSaleRequest(
        Guid? CustomerId,
        string? NewCustomerName,
        string? NewCustomerMobile,
        List<CreateSaleItemRequest> Items,
        decimal DiscountAmount,
        decimal TaxAmount,
        string PaymentMethodCode,
        decimal? AmountTendered);

}
