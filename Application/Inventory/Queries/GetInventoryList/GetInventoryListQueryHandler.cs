using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Application.Customers.Queries.GetCustomers;
using Shopio.Domain.Common;

namespace Shopio.Application.Inventory.Queries.GetInventoryList
{

    public record GetInventoryListQuery(string? Search, bool LowStockOnly, int Page = 1, int PageSize = 20)
        : IRequest<Result<PagedResult<InventoryItemDto>>>;

    public record InventoryItemDto(
        Guid ProductVariantId, string ProductName, string? VariantLabel, string? Sku, string? Barcode,
        decimal StockQty, decimal ReorderLevel, decimal SellingPrice
    );

    public class GetInventoryListHandler : IRequestHandler<GetInventoryListQuery, Result<PagedResult<InventoryItemDto>>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetInventoryListHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<PagedResult<InventoryItemDto>>> Handle(GetInventoryListQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<PagedResult<InventoryItemDto>>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            var page = request.Page > 0 ? request.Page : 1;
            var pageSize = request.PageSize is > 0 and <= 100 ? request.PageSize : 20;

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("SELECT * FROM fn_inventory_list(@tenantId, @search, @lowStockOnly, @page, @pageSize)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("search", (object?)request.Search ?? DBNull.Value);
            cmd.Parameters.AddWithValue("lowStockOnly", request.LowStockOnly);
            cmd.Parameters.AddWithValue("page", page);
            cmd.Parameters.AddWithValue("pageSize", pageSize);

            var items = new List<InventoryItemDto>();
            long totalCount = 0;

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                totalCount = reader.GetInt64(reader.GetOrdinal("total_count"));
                items.Add(new InventoryItemDto(
                    reader.GetGuid(reader.GetOrdinal("product_variant_id")),
                    reader.GetString(reader.GetOrdinal("product_name")),
                    reader.IsDBNull(reader.GetOrdinal("variant_label")) ? null : reader.GetString(reader.GetOrdinal("variant_label")),
                    reader.IsDBNull(reader.GetOrdinal("sku")) ? null : reader.GetString(reader.GetOrdinal("sku")),
                    reader.IsDBNull(reader.GetOrdinal("barcode")) ? null : reader.GetString(reader.GetOrdinal("barcode")),
                    reader.GetDecimal(reader.GetOrdinal("stock_qty")),
                    reader.GetDecimal(reader.GetOrdinal("reorder_level")),
                    reader.GetDecimal(reader.GetOrdinal("selling_price"))
                ));
            }

            return Result<PagedResult<InventoryItemDto>>.Success(new PagedResult<InventoryItemDto>(items, page, pageSize, totalCount));
        }
    }

}
