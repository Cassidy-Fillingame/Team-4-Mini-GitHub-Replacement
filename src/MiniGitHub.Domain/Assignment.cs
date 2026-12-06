namespace MiniGitHub.Domain;

public sealed class Assignment
{
    private Assignment() { }

    public Assignment(Guid assignmentId, string name, string description, DateTimeOffset dueDate)
    {
        SetDetails(name, description, dueDate);
        AssignmentId = assignmentId;
    }

    public Guid AssignmentId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset DueDate { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetDetails(string name, string description, DateTimeOffset dueDate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);

        Name = name.Trim();
        Description = description.Trim();
        DueDate = dueDate.ToUniversalTime();
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}
