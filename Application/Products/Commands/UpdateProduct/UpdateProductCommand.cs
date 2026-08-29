using MediatR;
using Npgsql;
using NpgsqlTypes;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;
using System.Data;

namespace Shopio.Application.Products.Commands.UpdateProduct
{

    public record UpdateProductCommand(Guid ProductId, string Name, Guid? CategoryId, string? Description, bool IsActive) : IRequest<Result<bool>>;

    public class UpdateProductHandler : IRequestHandler<UpdateProductCommand, Result<bool>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public UpdateProductHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<bool>> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<bool>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("sp_product_update", connection);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.Parameters.AddWithValue("p_tenant_id", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("p_product_id", request.ProductId);
            cmd.Parameters.AddWithValue("p_name", request.Name);
            cmd.Parameters.AddWithValue("p_category_id", (object?)request.CategoryId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_description", (object?)request.Description ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_is_active", request.IsActive);

            var pError = new NpgsqlParameter("o_error_code", NpgsqlDbType.Varchar) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(pError);
            await cmd.ExecuteNonQueryAsync(cancellationToken);

            var errorCode = pError.Value as string;
            if (!string.IsNullOrEmpty(errorCode))
                return Result<bool>.Failure(errorCode, "Product not found.");

            return Result<bool>.Success(true);
        }
    }

}
