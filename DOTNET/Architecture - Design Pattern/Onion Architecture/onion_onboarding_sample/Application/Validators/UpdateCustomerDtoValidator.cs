using FluentValidation;
using Application.DTOs;

namespace Application.Validators;

public class UpdateCustomerDtoValidator : AbstractValidator<UpdateCustomerDto>
{
    public UpdateCustomerDtoValidator()
    {
        RuleFor(x => x.ConsumerName)
            .NotEmpty()
            .MaximumLength(30);

        RuleFor(x => x.MobileNumber)
            .NotEmpty()
            .Length(10)
            .Matches("^[0-9]+$");
    }
}