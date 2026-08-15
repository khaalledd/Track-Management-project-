using FluentValidation;
using MusicDistribution.Application.DTOs.Tracks;

namespace MusicDistribution.Application.Validators;

public class CreateTrackRequestValidator
    : AbstractValidator<CreateTrackRequest>
{
    public CreateTrackRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.ArtistId)
            .GreaterThan(0);

        RuleFor(x => x.Isrc)
            .NotEmpty()
            .Length(12)
            .Matches("^[A-Z]{2}[A-Z0-9]{3}[A-Z0-9]{7}$");

        RuleFor(x => x.ReleaseDate)
            .NotEmpty();

        RuleFor(x => x.Genre)
            .NotEmpty()
            .MaximumLength(100);
    }
}
