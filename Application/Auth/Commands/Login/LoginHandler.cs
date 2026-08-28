using MediatR;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Identity;
using Npgsql;
using NpgsqlTypes;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;
using Shopio.Domain.Entities;
using System.Data;

namespace Shopio.Application.Auth.Commands.Login
{
    public class LoginHandler : IRequestHandler<LoginCommand, Result<LoginResult>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenService _jwtService;

        public LoginHandler(IDbConnectionFactory dbFactory, IPasswordHasher passwordHasher, IJwtTokenService jwtService)
        {
            _dbFactory = dbFactory;
            _passwordHasher = passwordHasher;
            _jwtService = jwtService;
        }

        public async Task<Result<LoginResult>> Handle(LoginCommand request, CancellationToken cancellationToken)
        {
            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();

            User? user = null;

            // ---- fn_user_login_lookup(identifier) ----
            using (var cmd = new NpgsqlCommand("SELECT * FROM fn_user_login_lookup(@identifier)", connection))
            {
                cmd.Parameters.AddWithValue("identifier", request.Identifier);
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
                        Email = reader.IsDBNull(reader.GetOrdinal("email")) ? null : reader.GetString(reader.GetOrdinal("email")),
                        Mobile = reader.IsDBNull(reader.GetOrdinal("mobile")) ? null : reader.GetString(reader.GetOrdinal("mobile")),
                        PasswordHash = reader.GetString(reader.GetOrdinal("password_hash")),
                        IsActive = reader.GetBoolean(reader.GetOrdinal("is_active")),
                        TenantStatus = reader.IsDBNull(reader.GetOrdinal("tenant_status")) ? null : reader.GetString(reader.GetOrdinal("tenant_status"))
                    };
                }
            }

            // ---- Verify credentials in C# — never in SQL ----
            if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
            {
                await WriteAuditAsync(connection, user?.TenantId, user?.UserId, "LOGIN_FAILED", request.IpAddress, cancellationToken);
                return Result<LoginResult>.Failure("INVALID_CREDENTIALS", "Email/mobile or password is incorrect.");
            }

            if (!user.IsActive)
                return Result<LoginResult>.Failure("ACCOUNT_DISABLED", "This account has been disabled. Contact your shop owner.");

            if (user.TenantStatus is "SUSPENDED" or "CANCELLED")
                return Result<LoginResult>.Failure("TENANT_SUSPENDED", "This shop's account is currently suspended.");

            // ---- Issue tokens ----
            var (accessToken, expiresIn) = _jwtService.GenerateAccessToken(user);
            var rawRefreshToken = _jwtService.GenerateRawRefreshToken();
            var refreshTokenHash = _jwtService.HashRefreshToken(rawRefreshToken);
            var refreshExpiresAt = DateTimeOffset.UtcNow.AddDays(14);

            using (var cmd = new NpgsqlCommand("sp_refresh_token_create", connection))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("p_user_id", user.UserId);
                cmd.Parameters.AddWithValue("p_tenant_id", (object?)user.TenantId ?? DBNull.Value);
                cmd.Parameters.AddWithValue("p_token_hash", refreshTokenHash);
                cmd.Parameters.AddWithValue("p_expires_at", refreshExpiresAt);
                cmd.Parameters.Add(new NpgsqlParameter("o_refresh_token_id", NpgsqlDbType.Uuid) { Direction = ParameterDirection.Output });
                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }

            using (var cmd = new NpgsqlCommand("sp_user_touch_last_login", connection))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("p_user_id", user.UserId);
                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }

            await WriteAuditAsync(connection, user.TenantId, user.UserId, "USER_LOGIN", request.IpAddress, cancellationToken);

            return Result<LoginResult>.Success(new LoginResult(
                user.UserId, user.TenantId, user.FullName, user.RoleCode,
                accessToken, expiresIn, rawRefreshToken));
        }

        private static async Task WriteAuditAsync(NpgsqlConnection connection, Guid? tenantId, Guid? userId, string actionCode, string ip, CancellationToken ct)
        {
            using var cmd = new NpgsqlCommand("sp_audit_log_write", connection);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("p_tenant_id", (object?)tenantId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_user_id", (object?)userId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_action_code", actionCode);
            cmd.Parameters.AddWithValue("p_entity_type", "user");
            cmd.Parameters.AddWithValue("p_entity_id", (object?)userId?.ToString() ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_ip_address", (object?)ip ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_metadata_json", DBNull.Value);
            await cmd.ExecuteNonQueryAsync(ct);
        }
    }

}
