using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MusicDistribution.Domain.Entities;

namespace MusicDistribution.Infrastructure.Persistence.Configurations;

public class TrackDistributionConfiguration
    : IEntityTypeConfiguration<TrackDistribution>
{
    public void Configure(
        EntityTypeBuilder<TrackDistribution> builder)
    {
        builder.ToTable("TrackDistributions");

        builder.HasKey(td => td.Id);

        builder.Property(td => td.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(td => td.SubmittedAt)
            .IsRequired();

        builder.HasOne(td => td.Track)
            .WithMany(t => t.Distributions)
            .HasForeignKey(td => td.TrackId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(td => td.Dsp)
            .WithMany(d => d.TrackDistributions)
            .HasForeignKey(td => td.DspId)
            .OnDelete(DeleteBehavior.Cascade);

        // A track should not be distributed
        // to the same DSP twice.
        builder.HasIndex(td => new
        {
            td.TrackId,
            td.DspId
        })
        .IsUnique();
    }
}