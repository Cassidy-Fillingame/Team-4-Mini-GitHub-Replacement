using Microsoft.EntityFrameworkCore;
using MiniGitHub.Application;
using MiniGitHub.Domain;

namespace MiniGitHub.Data.Repositories;

public sealed class AcceptanceRepository(MiniGitHubDbContext context) : IAcceptanceRepository
{
    public Task<bool> ExistsAsync(Guid studentId, Guid assignmentId, CancellationToken cancellationToken) =>
        context.AssignmentAcceptances.AnyAsync(acceptance =>
            acceptance.StudentId == studentId && acceptance.AssignmentId == assignmentId, cancellationToken);

    public async Task AddAsync(AssignmentAcceptance acceptance, CancellationToken cancellationToken) =>
        await context.AssignmentAcceptances.AddAsync(acceptance, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);
}
