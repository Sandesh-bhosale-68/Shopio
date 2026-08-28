using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;

namespace Shopio.Application.Dashboard.Queries.GetTopProducts
{
    public class GetTopProductsHandler : IRequestHandler<GetTopProductsQuery, Result<List<TopProductDto>>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetTopProductsHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<List<TopProductDto>>> Handle(GetTopProductsQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<List<TopProductDto>>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            var limit = request.Limit is > 0 and <= 50 ? request.Limit : 5;

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("SELECT * FROM fn_dashboard_top_products(@tenantId, @limit)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("limit", limit);

            var results = new List<TopProductDto>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new TopProductDto(
                    reader.GetString(reader.GetOrdinal("product_name")),
                    reader.IsDBNull(reader.GetOrdinal("variant_label")) ? null : reader.GetString(reader.GetOrdinal("variant_label")),
                    reader.GetDecimal(reader.GetOrdinal("qty_sold")),
                    reader.GetDecimal(reader.GetOrdinal("revenue"))
                ));
            }

            return Result<List<TopProductDto>>.Success(results);
        }
    }

}
