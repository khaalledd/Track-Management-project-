using Microsoft.EntityFrameworkCore;
using MusicDistribution.Application.Interfaces;
using MusicDistribution.Domain.Entities;
using MusicDistribution.Domain.Enums;
using MusicDistribution.Domain.Identity;

namespace MusicDistribution.Infrastructure.Persistence.Seed;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(
        AppDbContext context,
        IPasswordHasher passwordHasher)
    {
        // Make sure the database exists and migrations are applied.
        await context.Database.MigrateAsync();

        await SeedUsersAsync(context, passwordHasher);

        // Don't seed twice.
        if (await context.Artists.AnyAsync())
        {
            return;
        }

        var spotify = new Dsp("Spotify");
        var appleMusic = new Dsp("Apple Music");
        var youtube = new Dsp("YouTube");

        await context.Dsps.AddRangeAsync(
            spotify,
            appleMusic,
            youtube);

        var artists = new List<Artist>
        {
            new Artist(
                "The Midnight",
                "contact@themidnight.com",
                "United States"),

            new Artist(
                "Nova Lane",
                "nova@example.com",
                "United Kingdom"),

            new Artist(
                "Cairo Lights",
                "contact@cairolights.com",
                "Egypt"),

            new Artist(
                "Arctic Echo",
                "hello@arcticecho.com",
                "Canada")
        };

        await context.Artists.AddRangeAsync(artists);

        await context.SaveChangesAsync();

        var tracks = new List<Track>
        {
            new Track(
                "Neon Dreams",
                artists[0].Id,
                "USABC1234501",
                new DateTime(2025, 5, 10),
                "Synthwave"),

            new Track(
                "Night Drive",
                artists[0].Id,
                "USABC1234502",
                new DateTime(2025, 7, 20),
                "Electronic"),

            new Track(
                "Golden Hour",
                artists[1].Id,
                "GBXYZ1234501",
                new DateTime(2026, 1, 15),
                "Pop"),

            new Track(
                "Falling Again",
                artists[1].Id,
                "GBXYZ1234502",
                new DateTime(2026, 2, 12),
                "Pop"),

            new Track(
                "Cairo Nights",
                artists[2].Id,
                "EGDEF1234501",
                new DateTime(2025, 11, 1),
                "Arabic Pop"),

            new Track(
                "Desert Moon",
                artists[2].Id,
                "EGDEF1234502",
                new DateTime(2026, 3, 5),
                "Arabic Pop"),

            new Track(
                "Echoes",
                artists[3].Id,
                "CADGH1234501",
                new DateTime(2025, 8, 18),
                "Rock"),

            new Track(
                "Northern Sky",
                artists[3].Id,
                "CADGH1234502",
                new DateTime(2026, 4, 22),
                "Rock"),

            new Track(
                "Electric Heart",
                artists[1].Id,
                "GBXYZ1234503",
                new DateTime(2026, 5, 1),
                "Electronic"),

            new Track(
                "Last Sunrise",
                artists[2].Id,
                "EGDEF1234503",
                new DateTime(2026, 6, 10),
                "Indie")
        };

        // Tracks that were submitted but never sent anywhere. These stay
        // Submitted: with no delivery, there is nothing to call distributed.
        tracks[0].Submit();
        tracks[3].Submit();
        tracks[8].Submit();

        await context.Tracks.AddRangeAsync(tracks);

        // Saved before any delivery is added, because a TrackDistribution
        // needs its track's key.
        await context.SaveChangesAsync();

        // Deliveries. AddDistribution moves a Draft to Submitted on its own,
        // so the tracks below need no separate Submit() call.
        //
        // Track 2 → Spotify + Apple Music + YouTube
        tracks[1].AddDistribution(spotify.Id);
        tracks[1].AddDistribution(appleMusic.Id);
        tracks[1].AddDistribution(youtube.Id);

        // Track 3 → Spotify + Apple Music
        tracks[2].AddDistribution(spotify.Id);
        tracks[2].AddDistribution(appleMusic.Id);

        // Track 5 → Spotify + YouTube
        tracks[4].AddDistribution(spotify.Id);
        tracks[4].AddDistribution(youtube.Id);

        // Track 7 → Spotify + Apple Music + YouTube
        tracks[6].AddDistribution(spotify.Id);
        tracks[6].AddDistribution(appleMusic.Id);
        tracks[6].AddDistribution(youtube.Id);

        await context.SaveChangesAsync();

        // What each DSP came back with. Anything not named here stays Pending,
        // which is what a delivery looks like before a DSP has answered.
        SetDeliveryStatus(tracks[1], spotify.Id, DistributionStatus.Live);
        SetDeliveryStatus(tracks[1], appleMusic.Id, DistributionStatus.Live);
        SetDeliveryStatus(tracks[1], youtube.Id, DistributionStatus.Rejected);

        SetDeliveryStatus(tracks[2], spotify.Id, DistributionStatus.Live);
        SetDeliveryStatus(tracks[2], appleMusic.Id, DistributionStatus.Live);

        SetDeliveryStatus(tracks[4], spotify.Id, DistributionStatus.Rejected);

        // Only now can these be called distributed - each has at least one
        // delivery that is Pending or Live, which is what the status asserts.
        tracks[1].UpdateStatus(TrackStatus.Distributed);
        tracks[2].UpdateStatus(TrackStatus.Distributed);
        tracks[4].UpdateStatus(TrackStatus.Distributed);
        tracks[6].UpdateStatus(TrackStatus.Distributed);

        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Records a DSP's verdict on one delivery. Addressed by DSP rather than by
    /// position in a flat list, so that reordering the seed data above cannot
    /// silently move a rejection onto a different track.
    /// </summary>
    private static void SetDeliveryStatus(
        Track track,
        int dspId,
        DistributionStatus status)
    {
        var delivery = track.Distributions
            .Single(d => d.DspId == dspId);

        switch (status)
        {
            case DistributionStatus.Live:
                delivery.MarkLive();
                break;

            case DistributionStatus.Rejected:
                delivery.Reject();
                break;

            case DistributionStatus.Pending:
                break;

            default:
                throw new ArgumentOutOfRangeException(nameof(status));
        }
    }

    /// <summary>
    /// Seeds the two demo logins. Passwords are hashed here exactly as they
    /// would be on registration - the seeder has no privileged path that
    /// stores anything in plain text.
    /// </summary>
    private static async Task SeedUsersAsync(
        AppDbContext context,
        IPasswordHasher passwordHasher)
    {
        if (await context.UserAccounts.AnyAsync())
        {
            return;
        }

        var users = new List<UserAccount>
        {
            new UserAccount(
                "admin@musicdistribution.local",
                passwordHasher.Hash("Admin#2026"),
                Roles.Admin),

            // Exists so the Admin policy is demonstrably enforced: this
            // account authenticates fine and is still refused the writes.
            new UserAccount(
                "viewer@musicdistribution.local",
                passwordHasher.Hash("Viewer#2026"),
                Roles.Viewer)
        };

        await context.UserAccounts.AddRangeAsync(users);

        await context.SaveChangesAsync();
    }
}