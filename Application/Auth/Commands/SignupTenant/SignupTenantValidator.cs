using FluentValidation;

namespace Shopio.Application.Auth.Commands.SignupTenant
{
    public class SignupTenantValidator : AbstractValidator<SignupTenantCommand>
    {
        public SignupTenantValidator()
        {
            RuleFor(x => x.BusinessName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.BusinessTypeCode).NotEmpty().MaximumLength(40);
            RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
            RuleFor(x => x.OwnerFullName).NotEmpty().MaximumLength(120);

            RuleFor(x => x)
                .Must(x => !string.IsNullOrWhiteSpace(x.OwnerEmail) || !string.IsNullOrWhiteSpace(x.OwnerMobile))
                .WithMessage("Either email or mobile number is required.");

            RuleFor(x => x.OwnerEmail)
                .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.OwnerEmail));

            RuleFor(x => x.OwnerMobile)
                .Matches(@"^\+?[0-9]{10,15}$").When(x => !string.IsNullOrWhiteSpace(x.OwnerMobile))
                .WithMessage("Mobile number must be 10-15 digits, optionally prefixed with +.");

            RuleFor(x => x.Password)
                .NotEmpty()
                .MinimumLength(8)
                .WithMessage("Password must be at least 8 characters.");
        }
    }

}
