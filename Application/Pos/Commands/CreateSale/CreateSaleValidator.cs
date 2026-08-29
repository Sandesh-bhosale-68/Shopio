using FluentValidation;

namespace Shopio.Application.Pos.Commands.CreateSale
{

    public class CreateSaleValidator : AbstractValidator<CreateSaleCommand>
    {
        public CreateSaleValidator()
        {
            RuleFor(x => x.Items).NotEmpty().WithMessage("Cart cannot be empty.");
            RuleForEach(x => x.Items).ChildRules(item =>
            {
                item.RuleFor(i => i.Quantity).GreaterThan(0);
            });

            RuleFor(x => x.PaymentMethodCode).NotEmpty();
            RuleFor(x => x.DiscountAmount).GreaterThanOrEqualTo(0);
            RuleFor(x => x.TaxAmount).GreaterThanOrEqualTo(0);

            RuleFor(x => x.NewCustomerMobile)
                .Matches(@"^\+?[0-9]{10,15}$")
                .When(x => !string.IsNullOrWhiteSpace(x.NewCustomerMobile))
                .WithMessage("Mobile number must be 10-15 digits, optionally prefixed with +.");
        }
    }

}
