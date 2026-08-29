using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;

namespace Shopio.Application.Products.Queries.GetProductDetail
{

    public record GetProductDetailQuery(Guid ProductId) : IRequest<Result<ProductDetailDto>>;

    public record ProductDetailDto(
        Guid ProductId, string Name, Guid? CategoryId, string? CategoryName,
        string? Description, bool IsActive,
        List<ProductVariantDto> Variants, List<FieldValueViewDto> FieldValues
    );
    public record ProductVariantDto(Guid ProductVariantId, string? VariantLabel, string? Sku, string? Barcode, decimal SellingPrice, decimal CostPrice, decimal StockQty, decimal ReorderLevel);
    public record FieldValueViewDto(Guid FieldDefinitionId, string FieldLabel, string? ValueText);

    public class GetProductDetailHandler : IRequestHandler<GetProductDetailQuery, Result<ProductDetailDto>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetProductDetailHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<ProductDetailDto>> Handle(GetProductDetailQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<ProductDetailDto>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();

            Guid productId; string name; Guid? categoryId; string? categoryName; string? description; bool isActive;

            using (var cmd = new NpgsqlCommand("SELECT * FROM fn_product_detail(@tenantId, @productId)", connection))
            {
                cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
                cmd.Parameters.AddWithValue("productId", request.ProductId);
                using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken))
                    return Result<ProductDetailDto>.Failure("PRODUCT_NOT_FOUND", "Product not found.");

                productId = reader.GetGuid(reader.GetOrdinal("product_id"));
                name = reader.GetString(reader.GetOrdinal("name"));
                categoryId = reader.IsDBNull(reader.GetOrdinal("category_id")) ? null : reader.GetGuid(reader.GetOrdinal("category_id"));
                categoryName = reader.IsDBNull(reader.GetOrdinal("category_name")) ? null : reader.GetString(reader.GetOrdinal("category_name"));
                description = reader.IsDBNull(reader.GetOrdinal("description")) ? null : reader.GetString(reader.GetOrdinal("description"));
                isActive = reader.GetBoolean(reader.GetOrdinal("is_active"));
            }

            var variants = new List<ProductVariantDto>();
            using (var cmd = new NpgsqlCommand("SELECT * FROM fn_product_variants(@tenantId, @productId)", connection))
            {
                cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
                cmd.Parameters.AddWithValue("productId", request.ProductId);
                using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    variants.Add(new ProductVariantDto(
                        reader.GetGuid(reader.GetOrdinal("product_variant_id")),
                        reader.IsDBNull(reader.GetOrdinal("variant_label")) ? null : reader.GetString(reader.GetOrdinal("variant_label")),
                        reader.IsDBNull(reader.GetOrdinal("sku")) ? null : reader.GetString(reader.GetOrdinal("sku")),
                        reader.IsDBNull(reader.GetOrdinal("barcode")) ? null : reader.GetString(reader.GetOrdinal("barcode")),
                        reader.GetDecimal(reader.GetOrdinal("selling_price")),
                        reader.GetDecimal(reader.GetOrdinal("cost_price")),
                        reader.GetDecimal(reader.GetOrdinal("stock_qty")),
                        reader.GetDecimal(reader.GetOrdinal("reorder_level"))
                    ));
                }
            }

            var fieldValues = new List<FieldValueViewDto>();
            using (var cmd = new NpgsqlCommand("SELECT * FROM fn_entity_field_values(@tenantId, 'PRODUCT', @productId)", connection))
            {
                cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
                cmd.Parameters.AddWithValue("productId", request.ProductId);
                using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    fieldValues.Add(new FieldValueViewDto(
                        reader.GetGuid(reader.GetOrdinal("field_definition_id")),
                        reader.GetString(reader.GetOrdinal("field_label")),
                        reader.IsDBNull(reader.GetOrdinal("value_text")) ? null : reader.GetString(reader.GetOrdinal("value_text"))
                    ));
                }
            }

            return Result<ProductDetailDto>.Success(new ProductDetailDto(
                productId, name, categoryId, categoryName, description, isActive, variants, fieldValues));
        }
    }

}
