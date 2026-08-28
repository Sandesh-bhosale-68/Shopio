using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Shopio.Application.Auth.Commands.Login;
using Shopio.Application.Auth.Commands.RefreshToken;
using Shopio.Application.Auth.Commands.SignupTenant;
using Shopio.Domain.Common;

namespace Shopio.Controllers
{

    [ApiController]
    [Route("api/auth")]
    [AllowAnonymous]
    public class AuthController : ControllerBase
    {
        private readonly IMediator _mediator;

        public AuthController(IMediator mediator) => _mediator = mediator;

        [HttpPost("signup")]
        public async Task<IActionResult> Signup([FromBody] SignupRequest request, CancellationToken ct)
        {
            var command = new SignupTenantCommand(
                request.BusinessName,
                request.BusinessTypeCode,
                request.CurrencyCode ?? "INR",
                request.AddressLine,
                request.Gstin,
                request.OwnerFullName,
                request.OwnerEmail,
                request.OwnerMobile,
                request.Password,
                HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");

            var result = await _mediator.Send(command, ct);

            if (!result.IsSuccess)
                return BadRequest(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));

            return Ok(ApiResponse<SignupTenantResult>.Ok(result.Value!, "Account created successfully."));
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
        {
            var command = new LoginCommand(
                request.Identifier,
                request.Password,
                HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown");

            var result = await _mediator.Send(command, ct);

            if (!result.IsSuccess)
                return Unauthorized(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));

            return Ok(ApiResponse<LoginResult>.Ok(result.Value!, "Login successful."));
        }

        // POST /api/auth/refresh-token
        [HttpPost("refresh-token")]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request, CancellationToken ct)
        {
            var result = await _mediator.Send(new RefreshTokenCommand(request.RefreshToken), ct);

            if (!result.IsSuccess)
                return Unauthorized(ApiResponse<object>.Fail(result.ErrorCode!, result.ErrorMessage!));

            return Ok(ApiResponse<RefreshTokenResult>.Ok(result.Value!));
        }

    }
}

public record SignupRequest(
    string BusinessName,
    string BusinessTypeCode,
    string? CurrencyCode,
    string? AddressLine,
    string? Gstin,
    string OwnerFullName,
    string? OwnerEmail,
    string? OwnerMobile,
    string Password);

public record LoginRequest(string Identifier, string Password);

public record RefreshTokenRequest(string RefreshToken);

