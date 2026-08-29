using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;

namespace Shopio.Application.Customers.Queries.GetCustomerDetail
{

    public record GetCustomerDetailQuery(Guid CustomerId) : IRequest<Result<CustomerDetailDto>>;

    public record CustomerDetailDto(
        Guid CustomerId,
        string FullName,
        string? Mobile,
        decimal TotalSpent,
        int VisitCount,
        DateTimeOffset? LastVisitAt,
        DateTimeOffset CreatedAt,
        List<TimelineEventDto> Timeline
    );

    public record TimelineEventDto(long TimelineEventId, string EventType, Guid? ReferenceId, string Title, string? Detail, DateTimeOffset CreatedAt);

    public class GetCustomerDetailHandler : IRequestHandler<GetCustomerDetailQuery, Result<CustomerDetailDto>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetCustomerDetailHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<CustomerDetailDto>> Handle(GetCustomerDetailQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<CustomerDetailDto>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();

            Guid customerId; string fullName; string? mobile; decimal totalSpent; int visitCount;
            DateTimeOffset? lastVisitAt; DateTimeOffset createdAt;

            using (var cmd = new NpgsqlCommand("SELECT * FROM fn_customer_detail(@tenantId, @customerId)", connection))
            {
                cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
                cmd.Parameters.AddWithValue("customerId", request.CustomerId);

                using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken))
                    return Result<CustomerDetailDto>.Failure("CUSTOMER_NOT_FOUND", "Customer not found.");

                customerId = reader.GetGuid(reader.GetOrdinal("customer_id"));
                fullName = reader.GetString(reader.GetOrdinal("full_name"));
                mobile = reader.IsDBNull(reader.GetOrdinal("mobile")) ? null : reader.GetString(reader.GetOrdinal("mobile"));
                totalSpent = reader.GetDecimal(reader.GetOrdinal("total_spent"));
                visitCount = reader.GetInt32(reader.GetOrdinal("visit_count"));
                lastVisitAt = reader.IsDBNull(reader.GetOrdinal("last_visit_at")) ? null : reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("last_visit_at"));
                createdAt = reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at"));
            }

            var timeline = new List<TimelineEventDto>();
            using (var cmd = new NpgsqlCommand("SELECT * FROM fn_customer_timeline(@tenantId, @customerId, @limit)", connection))
            {
                cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
                cmd.Parameters.AddWithValue("customerId", request.CustomerId);
                cmd.Parameters.AddWithValue("limit", 20);

                using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    timeline.Add(new TimelineEventDto(
                        reader.GetInt64(reader.GetOrdinal("timeline_event_id")),
                        reader.GetString(reader.GetOrdinal("event_type")),
                        reader.IsDBNull(reader.GetOrdinal("reference_id")) ? null : reader.GetGuid(reader.GetOrdinal("reference_id")),
                        reader.GetString(reader.GetOrdinal("title")),
                        reader.IsDBNull(reader.GetOrdinal("detail")) ? null : reader.GetString(reader.GetOrdinal("detail")),
                        reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("created_at"))
                    ));
                }
            }

            return Result<CustomerDetailDto>.Success(new CustomerDetailDto(
                customerId, fullName, mobile, totalSpent, visitCount, lastVisitAt, createdAt, timeline));
        }
    }

}
