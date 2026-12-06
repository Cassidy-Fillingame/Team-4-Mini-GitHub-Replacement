namespace MiniGitHub.Domain;

public sealed class Submission
{
    private Submission() { }

    public Submission(Guid submissionId, Guid studentId, Guid assignmentId, string repositoryUrl)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(repositoryUrl);

        SubmissionId = submissionId;
        StudentId = studentId;
        AssignmentId = assignmentId;
        RepositoryUrl = repositoryUrl.Trim();
        SubmittedAt = DateTimeOffset.UtcNow;
        Status = SubmissionStatus.Submitted;
        _events.Add(new SubmissionEvent(Guid.NewGuid(), submissionId, SubmissionEventType.Submitted, SubmittedAt));
    }

    public Guid SubmissionId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public string RepositoryUrl { get; private set; } = string.Empty;
    public DateTimeOffset SubmittedAt { get; private set; }
    public SubmissionStatus Status { get; private set; }

    public void MarkReviewed()
    {
        Status = SubmissionStatus.Reviewed;
        AddEvent(SubmissionEventType.Reviewed);
    }

    public IReadOnlyCollection<SubmissionEvent> Events => _events;
    private readonly List<SubmissionEvent> _events = [];

    public void AddEvent(SubmissionEventType eventType)
    {
        _events.Add(new SubmissionEvent(Guid.NewGuid(), SubmissionId, eventType, DateTimeOffset.UtcNow));
    }
}
