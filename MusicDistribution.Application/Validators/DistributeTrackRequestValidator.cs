using FluentValidation;
using MusicDistribution.Application.DTOs.Tracks;

namespace MusicDistribution.Application.Validators;

public class DistributeTrackRequestValidator
    : AbstractValidator<DistributeTrackRequest>
{
    public DistributeTrackRequestValidator()
    {
        RuleFor(x => x.DspIds)
            .NotEmpty()
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage("DSP IDs must be unique.");

        RuleForEach(x => x.DspIds)
            .GreaterThan(0);
    }
}
