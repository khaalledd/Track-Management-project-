using FluentValidation;
using MusicDistribution.Application.DTOs.Auth;

namespace MusicDistribution.Application.Validators;

public class LoginRequestValidator
    : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        // No complexity rules on the way in: the password is only ever
        // compared against a stored hash here, and rejecting a short one
        // would tell the caller something about what is on file.
        RuleFor(x => x.Password)
            .NotEmpty();
    }
}
