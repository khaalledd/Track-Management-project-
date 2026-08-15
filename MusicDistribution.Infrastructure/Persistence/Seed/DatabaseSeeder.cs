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

        // Give different tracks different statuses.
        tracks[0].Submit();
        tracks[1].Submit();
        tracks[1].MarkAsDistributed();

        tracks[2].Submit();
        tracks[2].MarkAsDistributed();

        tracks[3].Submit();

        tracks[4].Submit();
        tracks[4].MarkAsDistributed();

        tracks[6].Submit();
        tracks[6].MarkAsDistributed();

        tracks[8].Submit();

        await context.Tracks.AddRangeAsync(tracks);

        await context.SaveChangesAsync();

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

        // Give distributions different statuses.
        var distributions =
            await context.TrackDistributions.ToListAsync();

        if (distributions.Count >= 3)
        {
            distributions[0].MarkLive();
            distributions[1].MarkLive();
            distributions[2].Reject();
        }

        if (distributions.Count >= 6)
        {
            distributions[3].MarkLive();
            distributions[4].MarkLive();
            distributions[5].Reject();
        }

        await context.SaveChangesAsync();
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