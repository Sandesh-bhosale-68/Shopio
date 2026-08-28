using MediatR;
using Shopio.Domain.Common;

namespace Shopio.Application.Auth.Commands.SignupTenant
{
    public record SignupTenantCommand(
     string BusinessName,
     string BusinessTypeCode,
     string CurrencyCode,
     string? AddressLine,
     string? Gstin,
     string OwnerFullName,
     string? OwnerEmail,
     string? OwnerMobile,
     string Password,
     string IpAddress
 ) : IRequest<Result<SignupTenantResult>>;

    public record SignupTenantResult(
        Guid TenantId,
        Guid UserId,
        string AccessToken,
        int ExpiresInSeconds,
        string RefreshToken
    );

}
