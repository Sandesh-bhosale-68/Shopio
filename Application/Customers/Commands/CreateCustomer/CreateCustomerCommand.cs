using MediatR;
using Npgsql;
using NpgsqlTypes;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;
using System.Data;

namespace Shopio.Application.Customers.Commands.CreateCustomer
{

    public record CreateCustomerCommand(string FullName, string? Mobile) : IRequest<Result<Guid>>;

    public class CreateCustomerHandler : IRequestHandler<CreateCustomerCommand, Result<Guid>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public CreateCustomerHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<Guid>> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<Guid>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("sp_customer_create", connection);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("p_tenant_id", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("p_full_name", request.FullName);
            cmd.Parameters.AddWithValue("p_mobile", (object?)request.Mobile ?? DBNull.Value);

            var pCustomerId = new NpgsqlParameter("o_customer_id", NpgsqlDbType.Uuid) { Direction = ParameterDirection.Output };
            var pError = new NpgsqlParameter("o_error_code", NpgsqlDbType.Varchar) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(pCustomerId);
            cmd.Parameters.Add(pError);

            await cmd.ExecuteNonQueryAsync(cancellationToken);

            var errorCode = pError.Value as string;
            if (!string.IsNullOrEmpty(errorCode))
            {
                var message = errorCode == "MOBILE_ALREADY_EXISTS"
                    ? "A customer with this mobile number already exists."
                    : "Could not create the customer.";
                return Result<Guid>.Failure(errorCode, message);
            }

            return Result<Guid>.Success((Guid)pCustomerId.Value!);
        }
    }

}
