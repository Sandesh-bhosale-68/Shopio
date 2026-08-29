using MediatR;
using Npgsql;
using NpgsqlTypes;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;
using System.Data;

namespace Shopio.Application.Customers.Commands.UpdateCustomer
{

    public record UpdateCustomerCommand(Guid CustomerId, string FullName, string? Mobile) : IRequest<Result<bool>>;

    public class UpdateCustomerHandler : IRequestHandler<UpdateCustomerCommand, Result<bool>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public UpdateCustomerHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<bool>> Handle(UpdateCustomerCommand request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<bool>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("sp_customer_update", connection);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("p_tenant_id", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("p_customer_id", request.CustomerId);
            cmd.Parameters.AddWithValue("p_full_name", request.FullName);
            cmd.Parameters.AddWithValue("p_mobile", (object?)request.Mobile ?? DBNull.Value);

            var pError = new NpgsqlParameter("o_error_code", NpgsqlDbType.Varchar) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(pError);

            await cmd.ExecuteNonQueryAsync(cancellationToken);

            var errorCode = pError.Value as string;
            if (!string.IsNullOrEmpty(errorCode))
            {
                var message = errorCode switch
                {
                    "CUSTOMER_NOT_FOUND" => "Customer not found.",
                    "MOBILE_ALREADY_EXISTS" => "Another customer already uses this mobile number.",
                    _ => "Could not update the customer."
                };
                return Result<bool>.Failure(errorCode, message);
            }

            return Result<bool>.Success(true);
        }
    }

}
