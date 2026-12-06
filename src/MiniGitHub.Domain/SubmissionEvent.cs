namespace MiniGitHub.Domain;

public sealed class SubmissionEvent
{
    private SubmissionEvent() { }

    public SubmissionEvent(Guid submissionEventId, Guid submissionId, SubmissionEventType eventType, DateTimeOffset occurredAt)
    {
        SubmissionEventId = submissionEventId;
        SubmissionId = submissionId;
        EventType = eventType;
        OccurredAt = occurredAt;
    }

    public Guid SubmissionEventId { get; private set; }
    public Guid SubmissionId { get; private set; }
    public SubmissionEventType EventType { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }
}
