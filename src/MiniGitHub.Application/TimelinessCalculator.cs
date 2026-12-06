namespace MiniGitHub.Application;

public sealed class TimelinessCalculator
{
    public string Calculate(DateTimeOffset submittedAt, DateTimeOffset dueDate)
    {
        if (submittedAt < dueDate)
        {
            return "Early";
        }

        if (submittedAt == dueDate)
        {
            return "On Time";
        }

        return "Late";
    }
}
