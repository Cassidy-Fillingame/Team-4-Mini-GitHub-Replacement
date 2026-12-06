using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniGitHub.Domain;

namespace MiniGitHub.Data.Configurations;

public sealed class AssignmentAcceptanceConfiguration : IEntityTypeConfiguration<AssignmentAcceptance>
{
    public void Configure(EntityTypeBuilder<AssignmentAcceptance> builder)
    {
        builder.ToTable("AssignmentAcceptances");
        builder.HasKey(acceptance => acceptance.AcceptanceId);
        builder.HasIndex(acceptance => new { acceptance.StudentId, acceptance.AssignmentId }).IsUnique();
        builder.Property(acceptance => acceptance.AcceptedAt).IsRequired();
    }
}
