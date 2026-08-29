using MediatR;
using Npgsql;
using NpgsqlTypes;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;
using System.Data;
using System.Text.Json;

namespace Shopio.Application.Products.Commands.CreateProduct
{

    public record ProductVariantInput(
        string? VariantLabel, string? Sku, string? Barcode,
        decimal SellingPrice, decimal CostPrice, decimal OpeningStock, decimal ReorderLevel);

    public record FieldValueInput(Guid FieldDefinitionId, string? ValueText);

    public record CreateProductCommand(
        string Name,
        Guid? CategoryId,
        string? Description,
        List<ProductVariantInput> Variants,
        List<FieldValueInput> FieldValues
    ) : IRequest<Result<Guid>>;

    public class CreateProductHandler : IRequestHandler<CreateProductCommand, Result<Guid>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public CreateProductHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null || _tenantContext.UserId is null)
                return Result<Guid>.Failure("NO_TENANT_CONTEXT", "No tenant/user associated with this session.");

            var variantsJson = JsonSerializer.Serialize(request.Variants.Select(v => new
            {
                variantLabel = v.VariantLabel,
                sku = v.Sku,
                barcode = v.Barcode,
                sellingPrice = v.SellingPrice,
                costPrice = v.CostPrice,
                openingStock = v.OpeningStock,
                reorderLevel = v.ReorderLevel
            }));

            var fieldValuesJson = JsonSerializer.Serialize(request.FieldValues.Select(f => new
            {
                fieldDefinitionId = f.FieldDefinitionId,
                valueText = f.ValueText
            }));

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("sp_product_create", connection);
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("p_tenant_id", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("p_user_id", _tenantContext.UserId.Value);
            cmd.Parameters.AddWithValue("p_name", request.Name);
            cmd.Parameters.AddWithValue("p_category_id", (object?)request.CategoryId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_description", (object?)request.Description ?? DBNull.Value);
            cmd.Parameters.Add(new NpgsqlParameter("p_variants", NpgsqlDbType.Jsonb) { Value = variantsJson });
            cmd.Parameters.Add(new NpgsqlParameter("p_field_values", NpgsqlDbType.Jsonb) { Value = fieldValuesJson });

            var pProductId = new NpgsqlParameter("o_product_id", NpgsqlDbType.Uuid) { Direction = ParameterDirection.Output };
            var pError = new NpgsqlParameter("o_error_code", NpgsqlDbType.Varchar) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(pProductId);
            cmd.Parameters.Add(pError);

            await cmd.ExecuteNonQueryAsync(cancellationToken);

            var errorCode = pError.Value as string;
            if (!string.IsNullOrEmpty(errorCode))
            {
                var message = errorCode switch
                {
                    "CATEGORY_NOT_FOUND" => "Selected category could not be found.",
                    "NO_VARIANTS" => "Add at least one variant (e.g. size/color/SKU) for this product.",
                    _ => "Could not create the product."
                };
                return Result<Guid>.Failure(errorCode, message);
            }

            return Result<Guid>.Success((Guid)pProductId.Value!);
        }
    }

}
