using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniGitHub.Domain;

namespace MiniGitHub.Data.Configurations;

public sealed class SubmissionEventConfiguration : IEntityTypeConfiguration<SubmissionEvent>
{
    public void Configure(EntityTypeBuilder<SubmissionEvent> builder)
    {
        builder.ToTable("SubmissionEvents");
        builder.HasKey(submissionEvent => submissionEvent.SubmissionEventId);
        builder.Property(submissionEvent => submissionEvent.EventType).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(submissionEvent => submissionEvent.OccurredAt).IsRequired();
    }
}
