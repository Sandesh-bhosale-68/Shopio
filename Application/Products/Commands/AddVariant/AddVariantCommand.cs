using MediatR;
using Npgsql;
using NpgsqlTypes;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;
using System.Data;

namespace Shopio.Application.Products.Commands.AddVariant
{

    public record AddVariantCommand(
        Guid ProductId, string? VariantLabel, string? Sku, string? Barcode,
        decimal SellingPrice, decimal CostPrice, decimal OpeningStock, decimal ReorderLevel
    ) : IRequest<Result<Guid>>;

    public class AddVariantHandler : IRequestHandler<AddVariantCommand, Result<Guid>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public AddVariantHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<Guid>> Handle(AddVariantCommand request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null || _tenantContext.UserId is null)
                return Result<Guid>.Failure("NO_TENANT_CONTEXT", "No tenant/user associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("sp_variant_add", connection);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("p_tenant_id", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("p_user_id", _tenantContext.UserId.Value);
            cmd.Parameters.AddWithValue("p_product_id", request.ProductId);
            cmd.Parameters.AddWithValue("p_variant_label", (object?)request.VariantLabel ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_sku", (object?)request.Sku ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_barcode", (object?)request.Barcode ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_selling_price", request.SellingPrice);
            cmd.Parameters.AddWithValue("p_cost_price", request.CostPrice);
            cmd.Parameters.AddWithValue("p_opening_stock", request.OpeningStock);
            cmd.Parameters.AddWithValue("p_reorder_level", request.ReorderLevel);

            var pVariantId = new NpgsqlParameter("o_variant_id", NpgsqlDbType.Uuid) { Direction = ParameterDirection.Output };
            var pError = new NpgsqlParameter("o_error_code", NpgsqlDbType.Varchar) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(pVariantId);
            cmd.Parameters.Add(pError);

            await cmd.ExecuteNonQueryAsync(cancellationToken);

            var errorCode = pError.Value as string;
            if (!string.IsNullOrEmpty(errorCode))
            {
                var message = errorCode switch
                {
                    "PRODUCT_NOT_FOUND" => "Product not found.",
                    "SKU_OR_BARCODE_ALREADY_EXISTS" => "This SKU or barcode is already used by another variant.",
                    _ => "Could not add the variant."
                };
                return Result<Guid>.Failure(errorCode, message);
            }

            return Result<Guid>.Success((Guid)pVariantId.Value!);
        }
    }

}
