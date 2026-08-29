using MediatR;
using Npgsql;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;
using System.Text.Json;

namespace Shopio.Application.Products.Queries.GetFieldDefinitions
{

    public record GetFieldDefinitionsQuery(string? AppliesTo) : IRequest<Result<List<FieldDefinitionDto>>>;

    public record FieldDefinitionDto(
        Guid FieldDefinitionId, string AppliesTo, string FieldName, string FieldLabel,
        string FieldType, bool IsRequired, short SortOrder, List<string> Options
    );

    public class GetFieldDefinitionsHandler : IRequestHandler<GetFieldDefinitionsQuery, Result<List<FieldDefinitionDto>>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public GetFieldDefinitionsHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<List<FieldDefinitionDto>>> Handle(GetFieldDefinitionsQuery request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null)
                return Result<List<FieldDefinitionDto>>.Failure("NO_TENANT_CONTEXT", "No tenant associated with this session.");

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("SELECT * FROM fn_field_definitions_list(@tenantId, @appliesTo)", connection);
            cmd.Parameters.AddWithValue("tenantId", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("appliesTo", (object?)request.AppliesTo ?? DBNull.Value);

            var results = new List<FieldDefinitionDto>();
            using var reader = await cmd.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                var optionsJson = reader.GetString(reader.GetOrdinal("options"));
                var options = JsonSerializer.Deserialize<List<string>>(optionsJson) ?? new();

                results.Add(new FieldDefinitionDto(
                    reader.GetGuid(reader.GetOrdinal("field_definition_id")),
                    reader.GetString(reader.GetOrdinal("applies_to")),
                    reader.GetString(reader.GetOrdinal("field_name")),
                    reader.GetString(reader.GetOrdinal("field_label")),
                    reader.GetString(reader.GetOrdinal("field_type")),
                    reader.GetBoolean(reader.GetOrdinal("is_required")),
                    reader.GetInt16(reader.GetOrdinal("sort_order")),
                    options
                ));
            }

            return Result<List<FieldDefinitionDto>>.Success(results);
        }
    }

}
