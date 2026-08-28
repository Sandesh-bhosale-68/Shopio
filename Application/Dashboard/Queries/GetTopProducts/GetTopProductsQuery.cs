using MediatR;
using Shopio.Domain.Common;

namespace Shopio.Application.Dashboard.Queries.GetTopProducts
{
    public record GetTopProductsQuery(int Limit = 5) : IRequest<Result<List<TopProductDto>>>;

    public record TopProductDto(string ProductName, string? VariantLabel, decimal QtySold, decimal Revenue);

}
