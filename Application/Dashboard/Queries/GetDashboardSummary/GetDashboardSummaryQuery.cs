using MediatR;
using Shopio.Domain.Common;

namespace Shopio.Application.Dashboard.Queries.GetDashboardSummary
{
    public record GetDashboardSummaryQuery : IRequest<Result<DashboardSummaryDto>>;

    public record DashboardSummaryDto(
        decimal TodaysSales,
        decimal YesterdaySales,
        int BillsMadeToday,
        int BillsMadeYesterday,
        int NewCustomersToday,
        int NewCustomersWeek,
        int LowStockCount
    );

}
