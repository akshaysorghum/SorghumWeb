using FluentValidation;

namespace Sorghum.Application;

public sealed class EnquiryRequestValidator : AbstractValidator<EnquiryRequest>
{
    public EnquiryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.CompanyOrFarm).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Phone).NotEmpty().Matches(@"^\+?[0-9\s()-]{7,20}$");
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email)).MaximumLength(254);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.State).NotEmpty().MaximumLength(100);
        RuleFor(x => x.QuantityRequired).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Message).NotEmpty().MaximumLength(3000);
    }
}
