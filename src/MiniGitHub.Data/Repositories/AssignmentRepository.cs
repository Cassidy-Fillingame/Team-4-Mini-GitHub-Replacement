using Microsoft.EntityFrameworkCore;
using MiniGitHub.Application;
using MiniGitHub.Domain;

namespace MiniGitHub.Data.Repositories;

public sealed class AssignmentRepository(MiniGitHubDbContext context) : IAssignmentRepository
{
    public Task<Assignment?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Assignments.FirstOrDefaultAsync(assignment => assignment.AssignmentId == id, cancellationToken);

    public async Task<IReadOnlyCollection<Assignment>> GetActiveAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        return await context.Assignments
            .Where(assignment => assignment.IsActive && assignment.DueDate >= now)
            .OrderBy(assignment => assignment.DueDate)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Assignment assignment, CancellationToken cancellationToken) =>
        await context.Assignments.AddAsync(assignment, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);
}
