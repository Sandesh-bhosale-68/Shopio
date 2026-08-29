using MediatR;
using Npgsql;
using NpgsqlTypes;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;
using System.Data;

namespace Shopio.Application.Inventory.Commands.AdjustStock
{

    public record AdjustStockCommand(Guid VariantId, decimal ChangeQty, string? Reason) : IRequest<Result<decimal>>;

    public class AdjustStockHandler : IRequestHandler<AdjustStockCommand, Result<decimal>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public AdjustStockHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<decimal>> Handle(AdjustStockCommand request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null || _tenantContext.UserId is null)
                return Result<decimal>.Failure("NO_TENANT_CONTEXT", "No tenant/user associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("sp_stock_adjust", connection);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("p_tenant_id", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("p_user_id", _tenantContext.UserId.Value);
            cmd.Parameters.AddWithValue("p_variant_id", request.VariantId);
            cmd.Parameters.AddWithValue("p_change_qty", request.ChangeQty);
            cmd.Parameters.AddWithValue("p_reason", (object?)request.Reason ?? DBNull.Value);

            var pNewStock = new NpgsqlParameter("o_new_stock_qty", NpgsqlDbType.Numeric) { Direction = ParameterDirection.Output };
            var pError = new NpgsqlParameter("o_error_code", NpgsqlDbType.Varchar) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(pNewStock);
            cmd.Parameters.Add(pError);

            await cmd.ExecuteNonQueryAsync(cancellationToken);

            var errorCode = pError.Value as string;
            if (!string.IsNullOrEmpty(errorCode))
            {
                var message = errorCode switch
                {
                    "VARIANT_NOT_FOUND" => "Product variant not found.",
                    "ZERO_ADJUSTMENT" => "Enter a non-zero adjustment amount.",
                    "RESULT_WOULD_BE_NEGATIVE" => "This adjustment would take stock below zero.",
                    _ => "Could not adjust stock."
                };
                return Result<decimal>.Failure(errorCode, message);
            }

            return Result<decimal>.Success((decimal)pNewStock.Value!);
        }
    }

}
