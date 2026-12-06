using MiniGitHub.Domain;

namespace MiniGitHub.Contracts;

public sealed record RegisterUserRequest(string Name, string Email, string Password, UserRole Role);
public sealed record LoginRequest(string Email, string Password);
public sealed record AuthResponse(string Token, string Email, UserRole Role);
public sealed record CreateAssignmentRequest(string Name, string Description, DateTimeOffset DueDate);
public sealed record AssignmentResponse(Guid Id, string Name, string Description, DateTimeOffset DueDate);
public sealed record AcceptAssignmentRequest(Guid StudentId);
public sealed record SubmissionRequest(Guid StudentId, Guid AssignmentId, string RepositoryUrl);
public sealed record SubmissionResponse(Guid Id, Guid StudentId, Guid AssignmentId, string StudentName, string RepositoryUrl, DateTimeOffset SubmittedAt, SubmissionStatus Status);
public sealed record SubmissionEventResponse(Guid Id, SubmissionEventType EventType, DateTimeOffset OccurredAt);
public sealed record TimelinessResponse(string Status);
