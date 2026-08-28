using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;

namespace Shopio.Application.Dashboard.Queries.GetSalesTrend
{
    public class GetSalesTrendHandler : IRequestHandler<GetSalesTrendQuery, Result<List<SalesTrendPointDto>>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetSalesTrendHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<List<SalesTrendPointDto>>> Handle(GetSalesTrendQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<List<SalesTrendPointDto>>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            var days = request.Days is > 0 and <= 90 ? request.Days : 7;

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("SELECT * FROM fn_dashboard_sales_trend(@tenantId, @days)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("days", days);

            var results = new List<SalesTrendPointDto>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new SalesTrendPointDto(
                    DateOnly.FromDateTime(reader.GetDateTime(reader.GetOrdinal("sale_date"))),
                    reader.GetDecimal(reader.GetOrdinal("total_amount"))
                ));
            }

            return Result<List<SalesTrendPointDto>>.Success(results);
        }
    }

}
