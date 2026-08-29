using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;

namespace Shopio.Application.Pos.Queries.GetPaymentMethods
{

    public record GetPaymentMethodsQuery : IRequest<Result<List<PaymentMethodDto>>>;

    public record PaymentMethodDto(string Code, string DisplayName, string? Icon);

    public class GetPaymentMethodsHandler : IRequestHandler<GetPaymentMethodsQuery, Result<List<PaymentMethodDto>>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetPaymentMethodsHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<List<PaymentMethodDto>>> Handle(GetPaymentMethodsQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<List<PaymentMethodDto>>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("SELECT * FROM fn_tenant_payment_methods(@tenantId)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);

            var results = new List<PaymentMethodDto>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new PaymentMethodDto(
                    reader.GetString(reader.GetOrdinal("code")),
                    reader.GetString(reader.GetOrdinal("display_name")),
                    reader.IsDBNull(reader.GetOrdinal("icon")) ? null : reader.GetString(reader.GetOrdinal("icon"))
                ));
            }

            return Result<List<PaymentMethodDto>>.Success(results);
        }
    }

}
