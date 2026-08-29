using MediatR;
using Npgsql;
using NpgsqlTypes;
using Shopio.Application.Common.Interfaces;
using Shopio.Domain.Common;
using System.Data;
using System.Text.Json;

namespace Shopio.Application.Pos.Commands.CreateSale
{
    public class CreateSaleHandler : IRequestHandler<CreateSaleCommand, Result<CreateSaleResult>>
    {
        private readonly IDbConnectionFactory _dbFactory;
        private readonly ITenantContext _tenantContext;

        public CreateSaleHandler(IDbConnectionFactory dbFactory, ITenantContext tenantContext)
        {
            _dbFactory = dbFactory;
            _tenantContext = tenantContext;
        }

        public async Task<Result<CreateSaleResult>> Handle(CreateSaleCommand request, CancellationToken cancellationToken)
        {
            if (_tenantContext.TenantId is null || _tenantContext.UserId is null)
                return Result<CreateSaleResult>.Failure("NO_TENANT_CONTEXT", "No tenant/user associated with this session.");

            var itemsJson = JsonSerializer.Serialize(request.Items.Select(i => new
            {
                product_variant_id = i.ProductVariantId,
                quantity = i.Quantity
            }));

            using var connection = (NpgsqlConnection)_dbFactory.CreateOpenConnection();
            using var cmd = new NpgsqlCommand("sp_create_sale", connection);
            cmd.CommandType = CommandType.StoredProcedure;

            cmd.Parameters.AddWithValue("p_tenant_id", _tenantContext.TenantId.Value);
            cmd.Parameters.AddWithValue("p_user_id", _tenantContext.UserId.Value);
            cmd.Parameters.AddWithValue("p_customer_id", (object?)request.CustomerId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_new_customer_name", (object?)request.NewCustomerName ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_new_customer_mobile", (object?)request.NewCustomerMobile ?? DBNull.Value);
            cmd.Parameters.Add(new NpgsqlParameter("p_items", NpgsqlDbType.Jsonb) { Value = itemsJson });
            cmd.Parameters.AddWithValue("p_discount_amount", request.DiscountAmount);
            cmd.Parameters.AddWithValue("p_tax_amount", request.TaxAmount);
            cmd.Parameters.AddWithValue("p_payment_method_code", request.PaymentMethodCode);
            cmd.Parameters.AddWithValue("p_amount_tendered", (object?)request.AmountTendered ?? DBNull.Value);
            cmd.Parameters.AddWithValue("p_ip_address", request.IpAddress);

            var pSaleId = new NpgsqlParameter("o_sale_id", NpgsqlDbType.Uuid) { Direction = ParameterDirection.Output };
            var pInvoiceNumber = new NpgsqlParameter("o_invoice_number", NpgsqlDbType.Varchar) { Direction = ParameterDirection.Output };
            var pTotalAmount = new NpgsqlParameter("o_total_amount", NpgsqlDbType.Numeric) { Direction = ParameterDirection.Output };
            var pChangeGiven = new NpgsqlParameter("o_change_given", NpgsqlDbType.Numeric) { Direction = ParameterDirection.Output };
            var pError = new NpgsqlParameter("o_error_code", NpgsqlDbType.Varchar) { Direction = ParameterDirection.Output };
            cmd.Parameters.Add(pSaleId);
            cmd.Parameters.Add(pInvoiceNumber);
            cmd.Parameters.Add(pTotalAmount);
            cmd.Parameters.Add(pChangeGiven);
            cmd.Parameters.Add(pError);

            await cmd.ExecuteNonQueryAsync(cancellationToken);

            var errorCode = pError.Value as string;
            if (!string.IsNullOrEmpty(errorCode))
                return Result<CreateSaleResult>.Failure(errorCode, MapError(errorCode));

            return Result<CreateSaleResult>.Success(new CreateSaleResult(
                (Guid)pSaleId.Value!,
                (string)pInvoiceNumber.Value!,
                (decimal)pTotalAmount.Value!,
                (decimal)pChangeGiven.Value!
            ));
        }

        private static string MapError(string code) => code switch
        {
            "EMPTY_CART" => "Add at least one item before completing the sale.",
            "INVALID_QUANTITY" => "One of the items has an invalid quantity.",
            "PRODUCT_NOT_FOUND" => "One of the items in the cart is no longer available.",
            "INSUFFICIENT_STOCK" => "Not enough stock for one of the items.",
            "INVALID_PAYMENT_METHOD" => "Please select a valid payment method.",
            "INSUFFICIENT_TENDER" => "Amount tendered is less than the total due.",
            "CUSTOMER_NOT_FOUND" => "Selected customer could not be found.",
            "INVALID_TOTAL" => "The total amount is invalid — check the discount/tax entered.",
            _ => "Could not complete the sale. Please try again."
        };
    }

}
