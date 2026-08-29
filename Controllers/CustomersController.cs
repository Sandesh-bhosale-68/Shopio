using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Shopio.Application.Customers.Commands.CreateCustomer;
using Shopio.Application.Customers.Commands.UpdateCustomer;
using Shopio.Application.Customers.Queries.GetCustomerDetail;
using Shopio.Application.Customers.Queries.GetCustomers;
using Shopio.Domain.Common;

namespace Shopio.Controllers
{
   
    [ApiController]
    [Route("api/customers")]
    [Authorize]
    public class CustomersController : ControllerBase
    {
        private readonly IMediator _mediator;

        public CustomersController(IMediator mediator) => _mediator = mediator;

        [HttpGet]
        public async Task<IActionResult> GetCustomers([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        {
            var result = await _mediator.Send(new GetCustomersQuery(search, page, pageSize), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<PagedResult<CustomerListItemDto>>.Ok(result.Value!));
        }

       
        [HttpGet("{id:guid}")]
        public async Task<IActionResult> GetDetail(Guid id, CancellationToken ct)
        {
            var result = await _mediator.Send(new GetCustomerDetailQuery(id), ct);
            if (!result.IsSuccess) return NotFound(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<CustomerDetailDto>.Ok(result.Value!));
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateCustomerRequest request, CancellationToken ct)
        {
            var result = await _mediator.Send(new CreateCustomerCommand(request.FullName, request.Mobile), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(new { customerId = result.Value }, "Customer added."));
        }

        [HttpPut("{id:guid}")]
        public async Task<IActionResult> Update(Guid id, [FromBody] UpdateCustomerRequest request, CancellationToken ct)
        {
            var result = await _mediator.Send(new UpdateCustomerCommand(id, request.FullName, request.Mobile), ct);
            if (!result.IsSuccess) return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));
            return Ok(ApiResponse<object>.Ok(new { }, "Customer updated."));
        }
    }

    public record CreateCustomerRequest(string FullName, string? Mobile);
    public record UpdateCustomerRequest(string FullName, string? Mobile);

}
