using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;

namespace Shopio.Application.Pos.Queries.SearchProducts
{

    public record SearchProductsQuery(string Query, int Limit = 12) : IRequest<Result<List<ProductSearchResultDto>>>;

    public record ProductSearchResultDto(
        Guid ProductVariantId,
        string ProductName,
        string? VariantLabel,
        string? Sku,
        decimal SellingPrice,
        decimal StockQty
    );

    public class SearchProductsHandler : IRequestHandler<SearchProductsQuery, Result<List<ProductSearchResultDto>>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public SearchProductsHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<List<ProductSearchResultDto>>> Handle(SearchProductsQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<List<ProductSearchResultDto>>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("SELECT * FROM fn_pos_search_products(@tenantId, @q, @limit)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("q", request.Query ?? "");
            cmd.Parameters.AddWithValue("limit", request.Limit is > 0 and <= 50 ? request.Limit : 12);

            var results = new List<ProductSearchResultDto>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new ProductSearchResultDto(
                    reader.GetGuid(reader.GetOrdinal("product_variant_id")),
                    reader.GetString(reader.GetOrdinal("product_name")),
                    reader.IsDBNull(reader.GetOrdinal("variant_label")) ? null : reader.GetString(reader.GetOrdinal("variant_label")),
                    reader.IsDBNull(reader.GetOrdinal("sku")) ? null : reader.GetString(reader.GetOrdinal("sku")),
                    reader.GetDecimal(reader.GetOrdinal("selling_price")),
                    reader.GetDecimal(reader.GetOrdinal("stock_qty"))
                ));
            }

            return Result<List<ProductSearchResultDto>>.Success(results);
        }
    }

}
