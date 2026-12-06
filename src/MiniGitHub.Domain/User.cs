namespace MiniGitHub.Domain;

public sealed class User
{
    private User() { }

    public User(Guid userId, string name, string email, UserRole role)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role));
        }

        UserId = userId;
        Name = name.Trim();
        Email = email.Trim();
        Role = role;
    }

    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }

    public void UpdateRole(UserRole role)
    {
        Role = role;
    }
}
