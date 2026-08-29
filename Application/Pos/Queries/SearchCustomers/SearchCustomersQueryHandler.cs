using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;

namespace Shopio.Application.Pos.Queries.SearchCustomers
{

    public record SearchCustomersQuery(string Query, int Limit = 8) : IRequest<Result<List<CustomerSearchResultDto>>>;

    public record CustomerSearchResultDto(Guid CustomerId, string FullName, string? Mobile, decimal TotalSpent, int VisitCount);

    public class SearchCustomersHandler : IRequestHandler<SearchCustomersQuery, Result<List<CustomerSearchResultDto>>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public SearchCustomersHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<List<CustomerSearchResultDto>>> Handle(SearchCustomersQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<List<CustomerSearchResultDto>>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("SELECT * FROM fn_pos_search_customers(@tenantId, @q, @limit)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("q", request.Query ?? "");
            cmd.Parameters.AddWithValue("limit", request.Limit is > 0 and <= 30 ? request.Limit : 8);

            var results = new List<CustomerSearchResultDto>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new CustomerSearchResultDto(
                    reader.GetGuid(reader.GetOrdinal("customer_id")),
                    reader.GetString(reader.GetOrdinal("full_name")),
                    reader.IsDBNull(reader.GetOrdinal("mobile")) ? null : reader.GetString(reader.GetOrdinal("mobile")),
                    reader.GetDecimal(reader.GetOrdinal("total_spent")),
                    reader.GetInt32(reader.GetOrdinal("visit_count"))
                ));
            }

            return Result<List<CustomerSearchResultDto>>.Success(results);
        }
    }

}
