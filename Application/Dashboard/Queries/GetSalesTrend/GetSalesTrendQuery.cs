using MediatR;
using Shopio.Domain.Common;

namespace Shopio.Application.Dashboard.Queries.GetSalesTrend
{

    public record GetSalesTrendQuery(int Days = 7) : IRequest<Result<List<SalesTrendPointDto>>>;

    public record SalesTrendPointDto(DateOnly SaleDate, decimal TotalAmount);

}
