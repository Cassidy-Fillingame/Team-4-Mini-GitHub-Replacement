namespace MiniGitHub.Domain;

public sealed class AssignmentAcceptance
{
    private AssignmentAcceptance() { }

    public AssignmentAcceptance(Guid acceptanceId, Guid studentId, Guid assignmentId)
    {
        AcceptanceId = acceptanceId;
        StudentId = studentId;
        AssignmentId = assignmentId;
        AcceptedAt = DateTimeOffset.UtcNow;
    }

    public Guid AcceptanceId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid AssignmentId { get; private set; }
    public DateTimeOffset AcceptedAt { get; private set; }
}
