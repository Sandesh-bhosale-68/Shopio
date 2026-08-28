using Shopio.Domain.Entities;
using System.Data;

namespace Shopio.Application.Common.Interfaces
{
    public interface IDbConnectionFactory
    {
        IDbConnection CreateOpenConnection();
    }

    public interface IPasswordHasher
    {
        string Hash(string plainTextPassword);
        bool Verify(string plainTextPassword, string passwordHash);
    }

    public interface IJwtTokenService
    {
        (string AccessToken, int ExpiresInSeconds) GenerateAccessToken(User user);
        string GenerateRawRefreshToken();
        string HashRefreshToken(string rawToken);
    }

    public interface ITenantContext
    {
        Guid? TenantId { get; }
        Guid? UserId { get; }
        string? RoleCode { get; }
        bool IsAuthenticated { get; }
    }

}
