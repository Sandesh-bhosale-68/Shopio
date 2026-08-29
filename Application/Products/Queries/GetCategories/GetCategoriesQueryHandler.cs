using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;

namespace Shopio.Application.Products.Queries.GetCategories
{

    public record GetCategoriesQuery : IRequest<Result<List<CategoryDto>>>;

    public record CategoryDto(Guid CategoryId, string Name, long ProductCount);

    public class GetCategoriesHandler : IRequestHandler<GetCategoriesQuery, Result<List<CategoryDto>>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetCategoriesHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<List<CategoryDto>>> Handle(GetCategoriesQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<List<CategoryDto>>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("SELECT * FROM fn_categories_list(@tenantId)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);

            var results = new List<CategoryDto>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                results.Add(new CategoryDto(
                    reader.GetGuid(reader.GetOrdinal("category_id")),
                    reader.GetString(reader.GetOrdinal("name")),
                    reader.GetInt64(reader.GetOrdinal("product_count"))
                ));
            }

            return Result<List<CategoryDto>>.Success(results);
        }
    }

}
