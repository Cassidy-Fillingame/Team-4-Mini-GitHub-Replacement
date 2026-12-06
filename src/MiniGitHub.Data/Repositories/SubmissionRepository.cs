using Microsoft.EntityFrameworkCore;
using MiniGitHub.Application;
using MiniGitHub.Domain;

namespace MiniGitHub.Data.Repositories;

public sealed class SubmissionRepository(MiniGitHubDbContext context) : ISubmissionRepository
{
    public async Task<IReadOnlyCollection<Submission>> GetByAssignmentAsync(Guid assignmentId, CancellationToken cancellationToken) =>
        await context.Submissions
            .Include(submission => submission.Events)
            .Where(submission => submission.AssignmentId == assignmentId)
            .OrderByDescending(submission => submission.SubmittedAt)
            .ToListAsync(cancellationToken);

    public Task<Submission?> GetMostRecentAsync(Guid studentId, Guid assignmentId, CancellationToken cancellationToken) =>
        context.Submissions
            .Include(submission => submission.Events)
            .Where(submission => submission.StudentId == studentId && submission.AssignmentId == assignmentId)
            .OrderByDescending(submission => submission.SubmittedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<Submission?> FindByIdAsync(Guid submissionId, CancellationToken cancellationToken) =>
        context.Submissions.Include(submission => submission.Events)
            .FirstOrDefaultAsync(submission => submission.SubmissionId == submissionId, cancellationToken);

    public async Task AddAsync(Submission submission, CancellationToken cancellationToken)
    {
        var existing = await context.Submissions
            .Include(record => record.Events)
            .Where(record =>
                record.StudentId == submission.StudentId &&
                record.AssignmentId == submission.AssignmentId)
            .ToListAsync(cancellationToken);

        if (existing.Count > 0)
        {
            context.Submissions.RemoveRange(existing);
        }

        await context.Submissions.AddAsync(submission, cancellationToken);
    }

    public async Task<bool> MarkReviewedAsync(Guid submissionId, CancellationToken cancellationToken)
    {
        var submission = await context.Submissions
            .FirstOrDefaultAsync(record => record.SubmissionId == submissionId, cancellationToken);
        if (submission is null)
        {
            return false;
        }

        var reviewedAt = DateTimeOffset.UtcNow;
        if (context.Database.IsRelational())
        {
            var rowsAffected = await context.Submissions
                .Where(record => record.SubmissionId == submissionId)
                .ExecuteUpdateAsync(setters =>
                    setters.SetProperty(record => record.Status, SubmissionStatus.Reviewed),
                    cancellationToken);
            if (rowsAffected != 1)
            {
                return false;
            }
        }
        else
        {
            context.Entry(submission).Property(record => record.Status).CurrentValue = SubmissionStatus.Reviewed;
        }

        await context.SubmissionEvents.AddAsync(
            new SubmissionEvent(Guid.NewGuid(), submissionId, SubmissionEventType.Reviewed, reviewedAt),
            cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return true;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);
}
