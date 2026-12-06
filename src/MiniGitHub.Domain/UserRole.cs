using System.Text.Json.Serialization;

namespace MiniGitHub.Domain;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum UserRole
{
    Student = 1,
    Instructor = 2
}
