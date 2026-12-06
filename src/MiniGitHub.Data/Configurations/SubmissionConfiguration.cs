using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniGitHub.Domain;

namespace MiniGitHub.Data.Configurations;

public sealed class SubmissionConfiguration : IEntityTypeConfiguration<Submission>
{
    public void Configure(EntityTypeBuilder<Submission> builder)
    {
        builder.ToTable("Submissions");
        builder.HasKey(submission => submission.SubmissionId);
        builder.Property(submission => submission.RepositoryUrl).HasMaxLength(2048).IsRequired();
        builder.Property(submission => submission.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(submission => submission.SubmittedAt).IsRequired();
        builder.HasIndex(submission => new { submission.StudentId, submission.AssignmentId }).IsUnique();
        builder.HasMany(submission => submission.Events)
            .WithOne()
            .HasForeignKey(submissionEvent => submissionEvent.SubmissionId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(submission => submission.Events).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
