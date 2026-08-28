using MediatR;
using Shopio.Domain.Common;

namespace Shopio.Application.Auth.Commands.RefreshToken
{
    public record RefreshTokenCommand(string RawRefreshToken) : IRequest<Result<RefreshTokenResult>>;

    public record RefreshTokenResult(string AccessToken, int ExpiresInSeconds, string RefreshToken);

}
