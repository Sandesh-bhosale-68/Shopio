using MediatR;
using Npgsql;
using NpgsqlTypes;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;
using System.Data;

namespace Shopio.Application.Products.Commands.UpdateVariant
{

    public record UpdateVariantCommand(
        Guid VariantId, string? VariantLabel, string? Sku, string? Barcode,
        decimal SellingPrice, decimal CostPrice, decimal ReorderLevel
    ) : IRequest<Result<bool>>;

    public class UpdateVariantHandler : IRequestHandler<UpdateVariantCommand, Result<bool>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public UpdateVariantHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<bool>> Handle(UpdateVariantCommand request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<bool>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("sp_variant_update", connection);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("p_tenant_id", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("p_variant_id", request.VariantId);
            cmd.Parameters.AddWithValue("p_variant_label", (object?)request.VariantLabel ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_sku", (object?)request.Sku ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_barcode", (object?)request.Barcode ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_selling_price", request.SellingPrice);
            cmd.Parameters.AddWithValue("p_cost_price", request.CostPrice);
            cmd.Parameters.AddWithValue("p_reorder_level", request.ReorderLevel);

            var pError = new NpgsqlParameter("o_error_code", NpgsqlDbType.Varchar) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(pError);
            await cmd.ExecuteNonQueryAsync(cancellationToken);

            var errorCode = pError.Value as string;
            if (!string.IsNullOrEmpty(errorCode))
            {
                var message = errorCode switch
                {
                    "VARIANT_NOT_FOUND" => "Variant not found.",
                    "SKU_OR_BARCODE_ALREADY_EXISTS" => "This SKU or barcode is already used by another variant.",
                    _ => "Could not update the variant."
                };
                return Result<bool>.Failure(errorCode, message);
            }

            return Result<bool>.Success(true);
        }
    }

}
