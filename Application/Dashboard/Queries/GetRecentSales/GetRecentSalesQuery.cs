using MediatR;
using Shopio.Domain.Common;

namespace Shopio.Application.Dashboard.Queries.GetRecentSales
{
    public record GetRecentSalesQuery(int Limit = 6) : IRequest<Result<List<RecentSaleDto>>>;

    public record RecentSaleDto(
        Guid SaleId,
        string InvoiceNumber,
        string CustomerName,
        string? Mobile,
        decimal BillAmount,
        DateTimeOffset SaleTime
    );

}
