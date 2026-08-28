using MediatR;
using Shopio.Domain.Common;

namespace Shopio.Application.Auth.Commands.Login
{
    public record LoginCommand(
     string Identifier,   
     string Password,
     string IpAddress
 ) : IRequest<Result<LoginResult>>;

    public record LoginResult(
        Guid UserId,
        Guid? TenantId,
        string FullName,
        string RoleCode,
        string AccessToken,
        int ExpiresInSeconds,
        string RefreshToken
    );

}
