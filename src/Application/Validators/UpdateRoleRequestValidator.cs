using Application.DTOs.Role;
using FluentValidation;

namespace Application.Validators;

public class UpdateRoleRequestValidator : AbstractValidator<UpdateRoleRequest>
{
    public UpdateRoleRequestValidator()
    {
        RuleFor(x => x.Name).MaximumLength(50).When(x => !string.IsNullOrEmpty(x.Name));
        RuleFor(x => x.Description).MaximumLength(200);
    }
}
