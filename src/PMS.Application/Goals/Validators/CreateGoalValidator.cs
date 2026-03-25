using FluentValidation;
using PMS.Application.Goals.Commands;

namespace PMS.Application.Goals.Validators;

public class CreateGoalValidator : AbstractValidator<CreateGoalCommand>
{
    public CreateGoalValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Goal title is required")
            .MaximumLength(300).WithMessage("Goal title must not exceed 300 characters");

        RuleFor(x => x.EmployeeId)
            .NotEmpty().WithMessage("Employee is required");

        RuleFor(x => x.Weight)
            .InclusiveBetween(1, 100).WithMessage("Weight must be between 1 and 100");

        RuleForEach(x => x.KeyResults).ChildRules(kr =>
        {
            kr.RuleFor(k => k.Title).NotEmpty().WithMessage("Key result title is required");
            kr.RuleFor(k => k.TargetValue).GreaterThan(0).WithMessage("Target value must be positive");
        });
    }
}
