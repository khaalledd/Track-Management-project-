namespace MusicDistribution.Domain.Entities;

public class Dsp
{
    public int Id { get; private set; }

    public string Name { get; private set; }

    public ICollection<TrackDistribution> TrackDistributions
    {
        get;
        private set;
    }

    private Dsp()
    {
        Name = string.Empty;
        TrackDistributions = new List<TrackDistribution>();
    }

    public Dsp(string name)
    {
        Name = name;
        TrackDistributions = new List<TrackDistribution>();
    }
}