namespace MusicDistribution.Domain.Entities;

public class Artist
{
    public int Id { get; private set; }

    public string Name { get; private set; }

    public string Email { get; private set; }

    public string Country { get; private set; }

    public ICollection<Track> Tracks { get; private set; }

    private Artist()
    {
        Name = string.Empty;
        Email = string.Empty;
        Country = string.Empty;
        Tracks = new List<Track>();
    }

    public Artist(
        string name,
        string email,
        string country)
    {
        Name = name;
        Email = email;
        Country = country;

        Tracks = new List<Track>();
    }
}