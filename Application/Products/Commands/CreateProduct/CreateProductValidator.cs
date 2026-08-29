using FluentValidation;

namespace Shopio.Application.Products.Commands.CreateProduct
{

    public class CreateProductValidator : AbstractValidator<CreateProductCommand>
    {
        public CreateProductValidator()
        {
            RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
            RuleFor(x => x.Variants).NotEmpty().WithMessage("Add at least one variant.");
            RuleForEach(x => x.Variants).ChildRules(v =>
            {
                v.RuleFor(i => i.SellingPrice).GreaterThanOrEqualTo(0);
                v.RuleFor(i => i.CostPrice).GreaterThanOrEqualTo(0);
                v.RuleFor(i => i.OpeningStock).GreaterThanOrEqualTo(0);
                v.RuleFor(i => i.ReorderLevel).GreaterThanOrEqualTo(0);
            });
        }
    }

}
