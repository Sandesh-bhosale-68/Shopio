using MediatR;
using Shopio.Domain.Common;

namespace Shopio.Application.Pos.Commands.CreateSale
{

    public record SaleCartItem(Guid ProductVariantId, decimal Quantity);

    /// <summary>
    /// No TenantId or UserId fields — both come from ITenantContext (JWT claims)
    /// inside the handler. Unit prices are NOT accepted from the client either;
    /// sp_create_sale looks them up server-side from product_variants.
    /// </summary>
    public record CreateSaleCommand(
        Guid? CustomerId,
        string? NewCustomerName,
        string? NewCustomerMobile,
        List<SaleCartItem> Items,
        decimal DiscountAmount,
        decimal TaxAmount,
        string PaymentMethodCode,
        decimal? AmountTendered,
        string IpAddress
    ) : IRequest<Result<CreateSaleResult>>;

    public record CreateSaleResult(
        Guid SaleId,
        string InvoiceNumber,
        decimal TotalAmount,
        decimal ChangeGiven
    );

}
