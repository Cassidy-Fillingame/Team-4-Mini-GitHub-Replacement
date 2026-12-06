using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MiniGitHub.Domain;

namespace MiniGitHub.Data;

public sealed class MiniGitHubDbContext : IdentityDbContext<IdentityUser<Guid>, IdentityRole<Guid>, Guid>
{
    public MiniGitHubDbContext(DbContextOptions<MiniGitHubDbContext> options)
        : base(options)
    {
    }

    public DbSet<User> DomainUsers { get; set; }
    public DbSet<Assignment> Assignments { get; set; }
    public DbSet<AssignmentAcceptance> AssignmentAcceptances { get; set; }
    public DbSet<Submission> Submissions { get; set; }
    public DbSet<SubmissionEvent> SubmissionEvents { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(MiniGitHubDbContext).Assembly);
    }
}
