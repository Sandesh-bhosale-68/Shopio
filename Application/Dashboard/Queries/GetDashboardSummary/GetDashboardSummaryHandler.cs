using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;

namespace Shopio.Application.Dashboard.Queries.GetDashboardSummary
{
    public class GetDashboardSummaryHandler : IRequestHandler<GetDashboardSummaryQuery, Result<DashboardSummaryDto>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetDashboardSummaryHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<DashboardSummaryDto>> Handle(GetDashboardSummaryQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<DashboardSummaryDto>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();

            using var cmd = new NpgsqlCommand("SELECT * FROM fn_dashboard_summary(@tenantId)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
                return Result<DashboardSummaryDto>.Failure("NOT_FOUND", "Could not load dashboard summary.");

            var dto = new DashboardSummaryDto(
                reader.GetDecimal(reader.GetOrdinal("todays_sales")),
                reader.GetDecimal(reader.GetOrdinal("yesterday_sales")),
                reader.GetInt32(reader.GetOrdinal("bills_made_today")),
                reader.GetInt32(reader.GetOrdinal("bills_made_yesterday")),
                reader.GetInt32(reader.GetOrdinal("new_customers_today")),
                reader.GetInt32(reader.GetOrdinal("new_customers_week")),
                reader.GetInt32(reader.GetOrdinal("low_stock_count"))
            );

            return Result<DashboardSummaryDto>.Success(dto);
        }
    }

}
