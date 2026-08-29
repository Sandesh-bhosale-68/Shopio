using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Application.Customers.Queries.GetCustomers;
using Shopio.Domain.Common;

namespace Shopio.Application.Inventory.Queries.GetStockLedger
{

    public record GetStockLedgerQuery(Guid VariantId, int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<StockLedgerEntryDto>>>;

    public record StockLedgerEntryDto(
        Guid StockTransactionId, decimal ChangeQty, string TransactionType, string ReferenceType,
        Guid? ReferenceId, string? CreatedByName, DateTimeOffset CreatedAt
    );

    public class GetStockLedgerHandler : IRequestHandler<GetStockLedgerQuery, Result<PagedResult<StockLedgerEntryDto>>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetStockLedgerHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<PagedResult<StockLedgerEntryDto>>> Handle(GetStockLedgerQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<PagedResult<StockLedgerEntryDto>>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            var page = request.Page > 0 ? request.Page : 1;
            var pageSize = request.PageSize is > 0 and <= 100 ? request.PageSize : 20;

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("SELECT * FROM fn_stock_ledger(@tenantId, @variantId, @page, @pageSize)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("variantId", request.VariantId);
            cmd.Parameters.AddWithValue("page", page);
            cmd.Parameters.AddWithValue("pageSize", pageSize);

            var items = new List<StockLedgerEntryDto>();
            long totalCount = 0;

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                totalCount = reader.GetInt64(reader.GetOrdinal("total_count"));
                items.Add(new StockLedgerEntryDto(
                    reader.GetGuid(reader.GetOrdinal("stock_transaction_id")),
                    reader.GetDecimal(reader.GetOrdinal("change_qty")),
                    reader.GetString(reader.GetOrdinal("transaction_type")),
                    reader.GetString(reader.GetOrdinal("reference_type")),
                    reader.IsDBNull(reader.GetOrdinal("reference_id")) ? null : reader.GetGuid(reader.GetOrdinal("reference_id")),
                    reader.IsDBNull(reader.GetOrdinal("created_by_name")) ? null : reader.GetString(reader.GetOrdinal("created_by_name")),
                    reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at"))
                ));
            }

            return Result<PagedResult<StockLedgerEntryDto>>.Success(new PagedResult<StockLedgerEntryDto>(items, page, pageSize, totalCount));
        }
    }

}
