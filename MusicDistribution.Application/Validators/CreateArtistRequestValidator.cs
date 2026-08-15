using FluentValidation;
using MusicDistribution.Application.DTOs.Artists;

namespace MusicDistribution.Application.Validators;

public class CreateArtistRequestValidator
    : AbstractValidator<CreateArtistRequest>
{
    public CreateArtistRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(150);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255);

        RuleFor(x => x.Country)
            .NotEmpty()
            .MaximumLength(100);
    }
}
