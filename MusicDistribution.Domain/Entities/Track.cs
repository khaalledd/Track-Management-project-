using MusicDistribution.Domain.Enums;
using MusicDistribution.Domain.Exceptions;

namespace MusicDistribution.Domain.Entities;

public class Track
{
    public int Id { get; private set; }

    public string Title { get; private set; }

    public int ArtistId { get; private set; }

    public Artist Artist { get; private set; } = null!;

    public string Isrc { get; private set; }

    public DateTime ReleaseDate { get; private set; }

    public string Genre { get; private set; }

    public TrackStatus Status { get; private set; }

    private readonly List<TrackDistribution> _distributions = new();

    public IReadOnlyCollection<TrackDistribution> Distributions =>
        _distributions.AsReadOnly();

    private Track()
    {
        Title = string.Empty;
        Isrc = string.Empty;
        Genre = string.Empty;
    }

    public Track(
        string title,
        int artistId,
        string isrc,
        DateTime releaseDate,
        string genre)
    {
        Title = title;
        ArtistId = artistId;
        Isrc = isrc;
        ReleaseDate = releaseDate;
        Genre = genre;

        Status = TrackStatus.Draft;
    }

    public void Submit()
    {
        if (Status != TrackStatus.Draft)
        {
            throw new DomainException(
                "Only draft tracks can be submitted.");
        }

        Status = TrackStatus.Submitted;
    }

    public void MarkAsDistributed()
    {
        if (Status != TrackStatus.Submitted)
        {
            throw new DomainException(
                "Only submitted tracks can be distributed.");
        }

        Status = TrackStatus.Distributed;
    }

    /// <summary>
    /// Queues a delivery of this track to a DSP.
    /// A draft moves to <see cref="TrackStatus.Submitted"/> as a side effect:
    /// sending a track to a DSP is what submitting it means, so requiring a
    /// separate status change first would make the caller state the same
    /// intent twice.
    /// </summary>
    public void AddDistribution(int dspId)
    {
        if (_distributions.Any(d => d.DspId == dspId))
        {
            throw new DomainException(
                "Track is already distributed to this DSP.");
        }

        _distributions.Add(
            new TrackDistribution(Id, dspId));

        if (Status == TrackStatus.Draft)
        {
            Status = TrackStatus.Submitted;
        }
    }

    public void UpdateStatus(TrackStatus newStatus)
    {
        if (newStatus == TrackStatus.Draft)
        {
            throw new DomainException(
                "A track cannot be moved back to Draft.");
        }

        if (Status == TrackStatus.Draft &&
            newStatus == TrackStatus.Distributed)
        {
            throw new DomainException(
                "A draft track must be submitted first.");
        }

        // "Distributed" is a claim about the outside world: it says the track
        // reached a DSP. A track with no deliveries, or whose only deliveries
        // were rejected, has reached nobody - so the status would be a lie.
        var hasValidDistribution = _distributions.Any(
            d => d.Status == DistributionStatus.Pending ||
                 d.Status == DistributionStatus.Live);

        if (Status == TrackStatus.Submitted &&
            newStatus == TrackStatus.Distributed &&
            !hasValidDistribution)
        {
            throw new DomainException(
                "A track must have at least one pending or live distribution " +
                "before it can be marked as distributed.");
        }

        if (Status == TrackStatus.Distributed &&
            newStatus != TrackStatus.Distributed)
        {
            throw new DomainException(
                "A distributed track cannot change status.");
        }

        Status = newStatus;
    }
}