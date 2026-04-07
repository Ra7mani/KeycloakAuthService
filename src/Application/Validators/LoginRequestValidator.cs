using FluentValidation;
using KeycloakAuthService.Application.DTOs;

namespace KeycloakAuthService.Application.Validators;


public sealed class LoginRequestValidator : AbstractValidator<LoginRequestDto>
{
   
    public LoginRequestValidator()
    {
        RuleFor(x => x.UsernameOrEmail)
            .NotEmpty().WithMessage("Username or email is required.")
            .MinimumLength(3).WithMessage("Username or email must be at least 3 characters long.")
            .MaximumLength(256).WithMessage("Username or email must not exceed 256 characters.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(6).WithMessage("Password must be at least 6 characters long.")
            .MaximumLength(256).WithMessage("Password must not exceed 256 characters.");
    }
}
