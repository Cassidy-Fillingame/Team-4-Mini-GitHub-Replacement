using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniGitHub.Domain;

namespace MiniGitHub.Data.Configurations;

public sealed class AssignmentConfiguration : IEntityTypeConfiguration<Assignment>
{
    public void Configure(EntityTypeBuilder<Assignment> builder)
    {
        builder.ToTable("Assignments");
        builder.HasKey(assignment => assignment.AssignmentId);
        builder.Property(assignment => assignment.Name).HasMaxLength(200).IsRequired();
        builder.Property(assignment => assignment.Description).HasMaxLength(4000).IsRequired();
        builder.Property(assignment => assignment.DueDate).IsRequired();
        builder.Property(assignment => assignment.IsActive).IsRequired();
    }
}
