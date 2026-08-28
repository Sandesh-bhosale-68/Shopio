using MediatR;
using Microsoft.AspNetCore.Connections;
using Microsoft.AspNetCore.Identity;
using Npgsql;
using NpgsqlTypes;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;
using Shopio.Domain.Entities;
using System.Data;

namespace Shopio.Application.Auth.Commands.SignupTenant
{
    public class SignupTenantHandler : IRequestHandler<SignupTenantCommand, Result<SignupTenantResult>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenService _jwtService;

        public SignupTenantHandler(IDbConnectionFactory dbFactory, IPasswordHasher passwordHasher, IJwtTokenService jwtService)
        {
            _dbFactory = dbFactory;
            _passwordHasher = passwordHasher;
            _jwtService = jwtService;
        }

        public async Task<Result<SignupTenantResult>> Handle(SignupTenantCommand request, CancellationToken cancellationToken)
        {
            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var transaction = connection.BeginTransaction();

            try
            {
                var passwordHash = _passwordHasher.Hash(request.Password);

                Guid tenantId;
                Guid userId;
                string? errorCode;

                // ---- Call sp_tenant_signup (creates Tenant + Owner User + Trial + Audit atomically) ----
                using (var cmd = new NpgsqlCommand("sp_tenant_signup", connection, transaction))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("p_business_name", request.BusinessName);
                    cmd.Parameters.AddWithValue("p_business_type_code", request.BusinessTypeCode);
                    cmd.Parameters.AddWithValue("p_currency_code", request.CurrencyCode);
                    cmd.Parameters.AddWithValue("p_address_line", (object?)request.AddressLine ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("p_gstin", (object?)request.Gstin ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("p_owner_full_name", request.OwnerFullName);
                    cmd.Parameters.AddWithValue("p_owner_email", (object?)request.OwnerEmail ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("p_owner_mobile", (object?)request.OwnerMobile ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("p_password_hash", passwordHash);
                    cmd.Parameters.AddWithValue("p_ip_address", (object?)request.IpAddress ?? DBNull.Value);

                    var pTenantId = new NpgsqlParameter("o_tenant_id", NpgsqlDbType.Uuid) { Direction = ParameterDirection.Output };
                    var pUserId = new NpgsqlParameter("o_user_id", NpgsqlDbType.Uuid) { Direction = ParameterDirection.Output };
                    var pError = new NpgsqlParameter("o_error_code", NpgsqlDbType.Varchar) { Direction = ParameterDirection.Output };
                    cmd.Parameters.Add(pTenantId);
                    cmd.Parameters.Add(pUserId);
                    cmd.Parameters.Add(pError);

                    await cmd.ExecuteNonQueryAsync(cancellationToken);

                    errorCode = pError.Value as string;
                    if (!string.IsNullOrEmpty(errorCode))
                    {
                        transaction.Rollback();
                        return Result<SignupTenantResult>.Failure(errorCode, MapSignupError(errorCode));
                    }

                    tenantId = (Guid)pTenantId.Value!;
                    userId = (Guid)pUserId.Value!;
                }

                // ---- Mint tokens so the user lands straight on the Dashboard ----
                var user = new User
                {
                    UserId = userId,
                    TenantId = tenantId,
                    RoleCode = "OWNER",
                    FullName = request.OwnerFullName,
                    Email = request.OwnerEmail,
                    Mobile = request.OwnerMobile,
                    IsActive = true,
                    TenantStatus = "TRIAL"
                };

                var (accessToken, expiresIn) = _jwtService.GenerateAccessToken(user);
                var rawRefreshToken = _jwtService.GenerateRawRefreshToken();
                var refreshTokenHash = _jwtService.HashRefreshToken(rawRefreshToken);
                var refreshExpiresAt = DateTimeOffset.UtcNow.AddDays(14);

                using (var cmd = new NpgsqlCommand("sp_refresh_token_create", connection, transaction))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("p_user_id", userId);
                    cmd.Parameters.AddWithValue("p_tenant_id", tenantId);
                    cmd.Parameters.AddWithValue("p_token_hash", refreshTokenHash);
                    cmd.Parameters.AddWithValue("p_expires_at", refreshExpiresAt);
                    cmd.Parameters.Add(new NpgsqlParameter("o_refresh_token_id", NpgsqlDbType.Uuid) { Direction = ParameterDirection.Output });
                    await cmd.ExecuteNonQueryAsync(cancellationToken);
                }

                transaction.Commit();

                return Result<SignupTenantResult>.Success(new SignupTenantResult(
                    tenantId, userId, accessToken, expiresIn, rawRefreshToken));
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        private static string MapSignupError(string code) => code switch
        {
            "EMAIL_ALREADY_EXISTS" => "An account with this email already exists.",
            "MOBILE_ALREADY_EXISTS" => "An account with this mobile number already exists.",
            "INVALID_BUSINESS_TYPE" => "Please select a valid business type.",
            _ => "Signup failed. Please try again."
        };
    }

}
