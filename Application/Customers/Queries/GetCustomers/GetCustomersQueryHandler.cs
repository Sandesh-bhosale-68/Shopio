using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;

namespace Shopio.Application.Customers.Queries.GetCustomers
{

    public record GetCustomersQuery(string? Search, int Page = 1, int PageSize = 20) : IRequest<Result<PagedResult<CustomerListItemDto>>>;

    public record CustomerListItemDto(
        Guid CustomerId,
        string FullName,
        string? Mobile,
        decimal TotalSpent,
        int VisitCount,
        DateTimeOffset? LastVisitAt,
        DateTimeOffset CreatedAt
    );

    public record PagedResult<T>(List<T> Items, int Page, int PageSize, long TotalCount);

    public class GetCustomersHandler : IRequestHandler<GetCustomersQuery, Result<PagedResult<CustomerListItemDto>>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetCustomersHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<PagedResult<CustomerListItemDto>>> Handle(GetCustomersQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<PagedResult<CustomerListItemDto>>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            var page = request.Page > 0 ? request.Page : 1;
            var pageSize = request.PageSize is > 0 and <= 100 ? request.PageSize : 20;

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("SELECT * FROM fn_customers_list(@tenantId, @search, @page, @pageSize)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("search", (object?)request.Search ?? DBNull.Value);
            cmd.Parameters.AddWithValue("page", page);
            cmd.Parameters.AddWithValue("pageSize", pageSize);

            var items = new List<CustomerListItemDto>();
            long totalCount = 0;

            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                totalCount = reader.GetInt64(reader.GetOrdinal("total_count"));
                items.Add(new CustomerListItemDto(
                    reader.GetGuid(reader.GetOrdinal("customer_id")),
                    reader.GetString(reader.GetOrdinal("full_name")),
                    reader.IsDBNull(reader.GetOrdinal("mobile")) ? null : reader.GetString(reader.GetOrdinal("mobile")),
                    reader.GetDecimal(reader.GetOrdinal("total_spent")),
                    reader.GetInt32(reader.GetOrdinal("visit_count")),
                    reader.IsDBNull(reader.GetOrdinal("last_visit_at")) ? null : reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("last_visit_at")),
                    reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at"))
                ));
            }

            return Result<PagedResult<CustomerListItemDto>>.Success(new PagedResult<CustomerListItemDto>(items, page, pageSize, totalCount));
        }
    }

}
