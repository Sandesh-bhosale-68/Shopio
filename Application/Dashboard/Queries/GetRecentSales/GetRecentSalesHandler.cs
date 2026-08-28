using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;

namespace Shopio.Application.Dashboard.Queries.GetRecentSales
{
    public class GetRecentSalesHandler : IRequestHandler<GetRecentSalesQuery, Result<List<RecentSaleDto>>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetRecentSalesHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<List<RecentSaleDto>>> Handle(GetRecentSalesQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<List<RecentSaleDto>>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            var limit = request.Limit is > 0 and <= 50 ? request.Limit : 6;

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("SELECT * FROM fn_dashboard_recent_sales(@tenantId, @limit)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("limit", limit);

            var results = new List<RecentSaleDto>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new RecentSaleDto(
                    reader.GetGuid(reader.GetOrdinal("sale_id")),
                    reader.GetString(reader.GetOrdinal("invoice_number")),
                    reader.GetString(reader.GetOrdinal("customer_name")),
                    reader.IsDBNull(reader.GetOrdinal("mobile")) ? null : reader.GetString(reader.GetOrdinal("mobile")),
                    reader.GetDecimal(reader.GetOrdinal("bill_amount")),
                    reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("sale_time"))
                ));
            }

            return Result<List<RecentSaleDto>>.Success(results);
        }
    }

}
