using FluentValidation;
using Application.DTOs;

namespace Application.Validators
{
    public class CreateCustomerDtoValidator : AbstractValidator<CreateCustomerDto>
    {
        public CreateCustomerDtoValidator()
        {
            RuleFor(x => x.ConsumerName)
                .NotEmpty().WithMessage("Customer name is required.")
                .MaximumLength(30).WithMessage("Customer name must not exceed 30 characters.");

            RuleFor(x => x.MobileNumber)
                .NotEmpty().WithMessage("Mobile number is required.")
                .Length(10).WithMessage("Mobile number must be exactly 10 digits.")
                .Matches("^[0-9]+$").WithMessage("Mobile number must contain only digits.");
        }
    }
}