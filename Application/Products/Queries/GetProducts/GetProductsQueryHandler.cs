using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Application.Customers.Queries.GetCustomers;
using Shopio.Domain.Common;

namespace Shopio.Application.Products.Queries.GetProducts
{

    public record GetProductsQuery(string? Search, Guid? CategoryId, int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<ProductListItemDto>>>;

    public record ProductListItemDto(
        Guid ProductId, string Name, string? CategoryName, bool IsActive,
        long VariantCount, decimal TotalStock, decimal MinPrice, decimal MaxPrice
    );

    public class GetProductsHandler : IRequestHandler<GetProductsQuery, Result<PagedResult<ProductListItemDto>>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetProductsHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<PagedResult<ProductListItemDto>>> Handle(GetProductsQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<PagedResult<ProductListItemDto>>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            var page = request.Page > 0 ? request.Page : 1;
            var pageSize = request.PageSize is > 0 and <= 100 ? request.PageSize : 20;

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("SELECT * FROM fn_products_list(@tenantId, @search, @categoryId, @page, @pageSize)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("search", (object?)request.Search ?? DBNull.Value);
            cmd.Parameters.AddWithValue("categoryId", (object?)request.CategoryId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("page", page);
            cmd.Parameters.AddWithValue("pageSize", pageSize);

            var items = new List<ProductListItemDto>();
            long totalCount = 0;

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                totalCount = reader.GetInt64(reader.GetOrdinal("total_count"));
                items.Add(new ProductListItemDto(
                    reader.GetGuid(reader.GetOrdinal("product_id")),
                    reader.GetString(reader.GetOrdinal("name")),
                    reader.IsDBNull(reader.GetOrdinal("category_name")) ? null : reader.GetString(reader.GetOrdinal("category_name")),
                    reader.GetBoolean(reader.GetOrdinal("is_active")),
                    reader.GetInt64(reader.GetOrdinal("variant_count")),
                    reader.GetDecimal(reader.GetOrdinal("total_stock")),
                    reader.GetDecimal(reader.GetOrdinal("min_price")),
                    reader.GetDecimal(reader.GetOrdinal("max_price"))
                ));
            }

            return Result<PagedResult<ProductListItemDto>>.Success(new PagedResult<ProductListItemDto>(items, page, pageSize, totalCount));
        }
    }

}
