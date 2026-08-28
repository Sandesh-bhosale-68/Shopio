using MediatR;
using Microsoft.AspNetCore.Connections;
using Npgsql;
using NpgsqlTypes;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;
using Shopio.Domain.Entities;
using System.Data;

namespace Shopio.Application.Auth.Commands.RefreshToken
{
    public class RefreshTokenHandler : IRequestHandler<RefreshTokenCommand, Result<RefreshTokenResult>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly IJwtTokenService _jwtService;

        public RefreshTokenHandler(IDbConnectionFactory dbFactory, IJwtTokenService jwtService)
        {
            _dbFactory = dbFactory;
            _jwtService = jwtService;
        }

        public async Task<Result<RefreshTokenResult>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
        {
            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();

            var oldHash = _jwtService.HashRefreshToken(request.RawRefreshToken);
            var newRawToken = _jwtService.GenerateRawRefreshToken();
            var newHash = _jwtService.HashRefreshToken(newRawToken);
            var newExpiresAt = DateTimeOffset.UtcNow.AddDays(14);

            Guid userId, tenantId;
            string? errorCode;

            using (var cmd = new NpgsqlCommand("sp_refresh_token_rotate", connection))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("p_old_token_hash", oldHash);
                cmd.Parameters.AddWithValue("p_new_token_hash", newHash);
                cmd.Parameters.AddWithValue("p_new_expires_at", newExpiresAt);

                var pUserId = new NpgsqlParameter("o_user_id", NpgsqlDbType.Uuid) { Direction = ParameterDirection.Output };
                var pTenantId = new NpgsqlParameter("o_tenant_id", NpgsqlDbType.Uuid) { Direction = ParameterDirection.Output };
                var pNewId = new NpgsqlParameter("o_new_refresh_token_id", NpgsqlDbType.Uuid) { Direction = ParameterDirection.Output };
                var pError = new NpgsqlParameter("o_error_code", NpgsqlDbType.Varchar) { Direction = ParameterDirection.Output };
                cmd.Parameters.Add(pUserId);
                cmd.Parameters.Add(pTenantId);
                cmd.Parameters.Add(pNewId);
                cmd.Parameters.Add(pError);

                await cmd.ExecuteNonQueryAsync(cancellationToken);

                errorCode = pError.Value as string;
                if (!string.IsNullOrEmpty(errorCode))
                    return Result<RefreshTokenResult>.Failure(errorCode, "Session expired. Please log in again.");

                userId = (Guid)pUserId.Value!;
                tenantId = pTenantId.Value is DBNull ? Guid.Empty : (Guid)pTenantId.Value!;
            }

            User? user = null;
            using (var cmd = new NpgsqlCommand("SELECT * FROM fn_user_by_id(@id)", connection))
            {
                cmd.Parameters.AddWithValue("id", userId);
                using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
                if (await reader.ReadAsync(cancellationToken))
                {
                    user = new User
                    {
                        UserId = reader.GetGuid(reader.GetOrdinal("user_id")),
                        TenantId = reader.IsDBNull(reader.GetOrdinal("tenant_id")) ? null : reader.GetGuid(reader.GetOrdinal("tenant_id")),
                        RoleId = reader.GetInt16(reader.GetOrdinal("role_id")),
                        RoleCode = reader.GetString(reader.GetOrdinal("role_code")),
                        FullName = reader.GetString(reader.GetOrdinal("full_name")),
                        IsActive = reader.GetBoolean(reader.GetOrdinal("is_active")),
                        TenantStatus = reader.IsDBNull(reader.GetOrdinal("tenant_status")) ? null : reader.GetString(reader.GetOrdinal("tenant_status"))
                    };
                }
            }

            if (user is null || !user.IsActive)
                return Result<RefreshTokenResult>.Failure("ACCOUNT_DISABLED", "This account is no longer active.");

            var (accessToken, expiresIn) = _jwtService.GenerateAccessToken(user);

            return Result<RefreshTokenResult>.Success(new RefreshTokenResult(accessToken, expiresIn, newRawToken));
        }
    }

}
