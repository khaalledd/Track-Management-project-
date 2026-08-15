using MusicDistribution.Application.DTOs.Auth;
using MusicDistribution.Application.DTOs.Tracks;
using MusicDistribution.Application.Validators;
using Xunit;

namespace MusicDistribution.UnitTests.Application;

public class CreateTrackRequestValidatorTests
{
    private readonly CreateTrackRequestValidator _validator = new();

    private static CreateTrackRequest Valid() => new()
    {
        Title = "Neon Dreams",
        ArtistId = 1,
        Isrc = "USABC1234501",
        ReleaseDate = new DateTime(2026, 5, 10),
        Genre = "Synthwave"
    };

    [Fact]
    public void A_complete_request_passes()
    {
        Assert.True(_validator.Validate(Valid()).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Title_is_required(string title)
    {
        var request = Valid();
        request.Title = title;

        Assert.False(_validator.Validate(request).IsValid);
    }

    [Fact]
    public void Genre_is_required()
    {
        var request = Valid();
        request.Genre = "";

        Assert.False(_validator.Validate(request).IsValid);
    }

    [Fact]
    public void Artist_id_must_be_positive()
    {
        var request = Valid();
        request.ArtistId = 0;

        Assert.False(_validator.Validate(request).IsValid);
    }

    [Theory]
    [InlineData("")]                 // missing
    [InlineData("USABC123450")]      // 11 characters
    [InlineData("USABC12345012")]    // 13 characters
    [InlineData("usabc1234501")]     // lowercase
    [InlineData("U1ABC1234501")]     // digit in the country code
    public void An_isrc_that_is_not_twelve_valid_characters_is_rejected(
        string isrc)
    {
        var request = Valid();
        request.Isrc = isrc;

        Assert.False(_validator.Validate(request).IsValid);
    }
}

public class DistributeTrackRequestValidatorTests
{
    private readonly DistributeTrackRequestValidator _validator = new();

    [Fact]
    public void At_least_one_dsp_is_required()
    {
        var result = _validator.Validate(
            new DistributeTrackRequest { DspIds = [] });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Duplicate_dsp_ids_are_rejected()
    {
        var result = _validator.Validate(
            new DistributeTrackRequest { DspIds = [1, 1] });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Dsp_ids_must_be_positive()
    {
        var result = _validator.Validate(
            new DistributeTrackRequest { DspIds = [1, 0] });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void A_list_of_distinct_positive_ids_passes()
    {
        var result = _validator.Validate(
            new DistributeTrackRequest { DspIds = [1, 2, 3] });

        Assert.True(result.IsValid);
    }
}

public class LoginRequestValidatorTests
{
    private readonly LoginRequestValidator _validator = new();

    [Fact]
    public void A_well_formed_login_passes()
    {
        var result = _validator.Validate(new LoginRequest
        {
            Email = "admin@musicdistribution.local",
            Password = "Admin#2026"
        });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-email")]
    public void The_email_must_look_like_an_email(string email)
    {
        var result = _validator.Validate(new LoginRequest
        {
            Email = email,
            Password = "Admin#2026"
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void The_password_is_required()
    {
        var result = _validator.Validate(new LoginRequest
        {
            Email = "admin@musicdistribution.local",
            Password = ""
        });

        Assert.False(result.IsValid);
    }
}
