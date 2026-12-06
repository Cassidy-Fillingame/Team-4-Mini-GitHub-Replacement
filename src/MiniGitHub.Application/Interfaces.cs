using MiniGitHub.Domain;

namespace MiniGitHub.Application;

public interface IUserRepository
{
    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken);
    Task AddAsync(User user, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IAssignmentRepository
{
    Task<Assignment?> FindByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<Assignment>> GetActiveAsync(CancellationToken cancellationToken);
    Task AddAsync(Assignment assignment, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IAcceptanceRepository
{
    Task<bool> ExistsAsync(Guid studentId, Guid assignmentId, CancellationToken cancellationToken);
    Task AddAsync(AssignmentAcceptance acceptance, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface ISubmissionRepository
{
    Task<IReadOnlyCollection<Submission>> GetByAssignmentAsync(Guid assignmentId, CancellationToken cancellationToken);
    Task<Submission?> GetMostRecentAsync(Guid studentId, Guid assignmentId, CancellationToken cancellationToken);
    Task<Submission?> FindByIdAsync(Guid submissionId, CancellationToken cancellationToken);
    Task<bool> MarkReviewedAsync(Guid submissionId, CancellationToken cancellationToken);
    Task AddAsync(Submission submission, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
