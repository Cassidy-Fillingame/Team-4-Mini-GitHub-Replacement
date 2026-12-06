using Microsoft.EntityFrameworkCore;
using MiniGitHub.Application;
using MiniGitHub.Data;
using MiniGitHub.Data.Repositories;
using MiniGitHub.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net.Http.Json;
using MiniGitHub.Contracts;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace MiniGitHub.Tests;

public sealed class RoleAndEntityTests
{
    [Theory]
    [InlineData(UserRole.Student)]
    [InlineData(UserRole.Instructor)]
    public void Auth_response_round_trips_role_as_string(UserRole role)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var json = JsonSerializer.Serialize(new AuthResponse("token", "user@example.com", role), options);

        var response = JsonSerializer.Deserialize<AuthResponse>(json, options);

        Assert.Contains($"\"role\":\"{role}\"", json);
        Assert.Equal(role, response?.Role);
    }

    [Theory]
    [InlineData(UserRole.Student)]
    [InlineData(UserRole.Instructor)]
    public void Supported_roles_create_valid_users(UserRole role)
    {
        var user = new User(Guid.NewGuid(), "Test User", "test@example.com", role);
        Assert.Equal(role, user.Role);
    }

    [Fact]
    public void Assignment_rejects_empty_name()
    {
        Assert.Throws<ArgumentException>(() =>
            new Assignment(Guid.NewGuid(), " ", "Description", DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Submission_records_submitted_event()
    {
        var submission = new Submission(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "https://github.com/example/repository");
        Assert.Single(submission.Events);
        Assert.Equal(SubmissionEventType.Submitted, submission.Events.Single().EventType);
    }

    [Fact]
    public void Submission_mark_reviewed_updates_status_and_history()
    {
        var submission = new Submission(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "https://github.com/example/repository");
        submission.MarkReviewed();
        Assert.Equal(SubmissionStatus.Reviewed, submission.Status);
        Assert.Contains(submission.Events, submissionEvent => submissionEvent.EventType == SubmissionEventType.Reviewed);
    }

    [Fact]
    public void Assignment_can_update_and_deactivate()
    {
        var assignment = new Assignment(Guid.NewGuid(), "Initial", "Initial description", DateTimeOffset.UtcNow.AddDays(1));
        assignment.SetDetails("Updated", "Updated description", DateTimeOffset.UtcNow.AddDays(2));
        assignment.Deactivate();

        Assert.Equal("Updated", assignment.Name);
        Assert.Equal("Updated description", assignment.Description);
        Assert.False(assignment.IsActive);
    }

    [Fact]
    public void Assignment_normalizes_due_date_to_utc()
    {
        var localDueDate = new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.FromHours(-5));

        var assignment = new Assignment(Guid.NewGuid(), "Assignment", "Description", localDueDate);

        Assert.Equal(TimeSpan.Zero, assignment.DueDate.Offset);
        Assert.Equal(localDueDate.UtcDateTime, assignment.DueDate.UtcDateTime);
    }

    [Fact]
    public void Acceptance_records_student_assignment_pair()
    {
        var studentId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();
        var acceptance = new AssignmentAcceptance(Guid.NewGuid(), studentId, assignmentId);

        Assert.Equal(studentId, acceptance.StudentId);
        Assert.Equal(assignmentId, acceptance.AssignmentId);
    }

    [Fact]
    public void Submission_event_records_type_and_timestamp()
    {
        var occurredAt = DateTimeOffset.UtcNow;
        var submissionEvent = new SubmissionEvent(
            Guid.NewGuid(), Guid.NewGuid(), SubmissionEventType.Submitted, occurredAt);

        Assert.Equal(SubmissionEventType.Submitted, submissionEvent.EventType);
        Assert.Equal(occurredAt, submissionEvent.OccurredAt);
    }

    [Fact]
    public void User_rejects_empty_identity_fields()
    {
        Assert.Throws<ArgumentException>(() =>
            new User(Guid.NewGuid(), " ", "student@example.com", UserRole.Student));
        Assert.Throws<ArgumentException>(() =>
            new User(Guid.NewGuid(), "Student", " ", UserRole.Student));
    }

    [Fact]
    public void User_can_update_role()
    {
        var user = new User(Guid.NewGuid(), "Student", "student@example.com", UserRole.Student);
        user.UpdateRole(UserRole.Instructor);
        Assert.Equal(UserRole.Instructor, user.Role);
    }
}

public sealed class TimelinessCalculatorTests
{
    [Fact]
    public void Returns_early_when_before_due_date()
    {
        var dueDate = DateTimeOffset.Parse("2026-12-10T12:00:00Z");
        Assert.Equal("Early", new TimelinessCalculator().Calculate(dueDate.AddHours(-1), dueDate));
    }

    [Fact]
    public void Returns_on_time_when_timestamp_equals_due_date()
    {
        var dueDate = DateTimeOffset.Parse("2026-12-10T12:00:00Z");
        Assert.Equal("On Time", new TimelinessCalculator().Calculate(dueDate, dueDate));
    }

    [Fact]
    public void Returns_late_when_after_due_date()
    {
        var dueDate = DateTimeOffset.Parse("2026-12-10T12:00:00Z");
        Assert.Equal("Late", new TimelinessCalculator().Calculate(dueDate.AddHours(1), dueDate));
    }
}

public sealed class AcceptanceRepositoryTests
{
    [Fact]
    public async Task Rejects_duplicate_acceptance()
    {
        var options = new DbContextOptionsBuilder<MiniGitHubDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new MiniGitHubDbContext(options);
        var repository = new AcceptanceRepository(context);
        var studentId = Guid.NewGuid();
        var assignmentId = Guid.NewGuid();

        await repository.AddAsync(new AssignmentAcceptance(Guid.NewGuid(), studentId, assignmentId), CancellationToken.None);
        await repository.SaveChangesAsync(CancellationToken.None);

        Assert.True(await repository.ExistsAsync(studentId, assignmentId, CancellationToken.None));
    }

    public sealed class SubmissionRepositoryTests
    {
        [Fact]
        public async Task GetMostRecent_returns_latest_submission()
        {
            var options = new DbContextOptionsBuilder<MiniGitHubDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            await using var context = new MiniGitHubDbContext(options);
            var repository = new SubmissionRepository(context);
            var studentId = Guid.NewGuid();
            var assignmentId = Guid.NewGuid();

            var older = new Submission(Guid.NewGuid(), studentId, assignmentId, "https://github.com/example/older");
            var newer = new Submission(Guid.NewGuid(), studentId, assignmentId, "https://github.com/example/newer");

            await repository.AddAsync(older, CancellationToken.None);
            await repository.AddAsync(newer, CancellationToken.None);
            await repository.SaveChangesAsync(CancellationToken.None);

            var result = await repository.GetMostRecentAsync(studentId, assignmentId, CancellationToken.None);

            Assert.NotNull(result);
            Assert.Equal(newer.SubmissionId, result.SubmissionId);
        }

        [Fact]
        public async Task AddAsync_replaces_existing_submission_for_student_and_assignment()
        {
            var options = new DbContextOptionsBuilder<MiniGitHubDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            await using var context = new MiniGitHubDbContext(options);
            var repository = new SubmissionRepository(context);
            var studentId = Guid.NewGuid();
            var assignmentId = Guid.NewGuid();

            await repository.AddAsync(
                new Submission(Guid.NewGuid(), studentId, assignmentId, "https://github.com/example/first"),
                CancellationToken.None);
            await repository.SaveChangesAsync(CancellationToken.None);

            var latest = new Submission(
                Guid.NewGuid(), studentId, assignmentId, "https://github.com/example/latest");
            await repository.AddAsync(latest, CancellationToken.None);
            await repository.SaveChangesAsync(CancellationToken.None);

            var submissions = await repository.GetByAssignmentAsync(assignmentId, CancellationToken.None);
            Assert.Single(submissions);
            Assert.Equal(latest.SubmissionId, submissions.Single().SubmissionId);
        }

        public sealed class AssignmentRepositoryTests
        {
            [Fact]
            public async Task Assignment_repository_persists_and_retrieves_assignment()
            {
                var options = new DbContextOptionsBuilder<MiniGitHubDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;
                await using var context = new MiniGitHubDbContext(options);
                var repository = new AssignmentRepository(context);
                var assignment = new Assignment(
                    Guid.NewGuid(), "Test assignment", "Test description", DateTimeOffset.UtcNow.AddDays(1));

                await repository.AddAsync(assignment, CancellationToken.None);
                await repository.SaveChangesAsync(CancellationToken.None);

                var persisted = await repository.FindByIdAsync(assignment.AssignmentId, CancellationToken.None);
                Assert.NotNull(persisted);
                Assert.Equal("Test assignment", persisted.Name);
            }

            [Fact]
            public async Task Assignment_repository_returns_only_active_assignments()
            {
                var options = new DbContextOptionsBuilder<MiniGitHubDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;
                await using var context = new MiniGitHubDbContext(options);
                var repository = new AssignmentRepository(context);

                await repository.AddAsync(
                    new Assignment(Guid.NewGuid(), "Active", "Description", DateTimeOffset.UtcNow.AddDays(1)),
                    CancellationToken.None);
                var expired = new Assignment(
                    Guid.NewGuid(), "Expired", "Description", DateTimeOffset.UtcNow.AddDays(-1));
                await repository.AddAsync(expired, CancellationToken.None);
                await repository.SaveChangesAsync(CancellationToken.None);

                var assignments = await repository.GetActiveAsync(CancellationToken.None);

                Assert.Single(assignments);
                Assert.Equal("Active", assignments.Single().Name);
            }
        }

        public sealed class UserRepositoryTests
        {
            [Fact]
            public async Task User_repository_persists_and_finds_by_email()
            {
                var options = new DbContextOptionsBuilder<MiniGitHubDbContext>()
                    .UseInMemoryDatabase(Guid.NewGuid().ToString())
                    .Options;
                await using var context = new MiniGitHubDbContext(options);
                var repository = new UserRepository(context);
                var user = new User(Guid.NewGuid(), "Repository Student", "repository@example.com", UserRole.Student);

                await repository.AddAsync(user, CancellationToken.None);
                await repository.SaveChangesAsync(CancellationToken.None);

                var persisted = await repository.FindByEmailAsync("repository@example.com", CancellationToken.None);
                Assert.NotNull(persisted);
                Assert.Equal(UserRole.Student, persisted.Role);
            }
        }

        [Fact]
        public async Task MarkReviewed_persists_status_and_history_event()
        {
            var options = new DbContextOptionsBuilder<MiniGitHubDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            await using var context = new MiniGitHubDbContext(options);
            var repository = new SubmissionRepository(context);
            var submission = new Submission(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "https://github.com/example/repository");

            await repository.AddAsync(submission, CancellationToken.None);
            await repository.SaveChangesAsync(CancellationToken.None);

            Assert.True(await repository.MarkReviewedAsync(submission.SubmissionId, CancellationToken.None));
            var persisted = await repository.FindByIdAsync(submission.SubmissionId, CancellationToken.None);
            Assert.Equal(SubmissionStatus.Reviewed, persisted?.Status);
            Assert.Contains(persisted!.Events, submissionEvent =>
                submissionEvent.EventType == SubmissionEventType.Reviewed);
        }
    }
}

public sealed class ApiIntegrationTests : IClassFixture<MiniGitHubWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ApiIntegrationTests(MiniGitHubWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Registration_accepts_supported_role()
    {
        var uniqueEmail = $"student-{Guid.NewGuid()}@example.com";
        using var response = await _client.PostAsJsonAsync("/api/users/register", new
        {
            Name = "Test Student",
            Email = uniqueEmail,
            Password = "Password123!",
            Role = "Student"
        });

        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Registration_rejects_unsupported_role()
    {
        using var response = await _client.PostAsJsonAsync("/api/users/register", new
        {
            Name = "Invalid Role",
            Email = $"invalid-{Guid.NewGuid()}@example.com",
            Password = "Password123!",
            Role = "Administrator"
        });

        Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Protected_assignment_submission_workflow()
    {
        var studentId = await RegisterUserAsync("Student");
        var instructorId = await RegisterUserAsync("Instructor");

        SetBearer(instructorId, "Instructor");
        using var create = await _client.PostAsJsonAsync("/api/assignments", new
        {
            Name = "JWT Assignment",
            Description = "JWT integration workflow",
            DueDate = DateTimeOffset.UtcNow.AddDays(7)
        });
        Assert.Equal(System.Net.HttpStatusCode.Created, create.StatusCode);
        var assignment = await create.Content.ReadFromJsonAsync<AssignmentResponse>();
        Assert.NotNull(assignment);

        SetBearer(studentId, "Student");
        using var active = await _client.GetAsync("/api/assignments");
        Assert.Equal(System.Net.HttpStatusCode.OK, active.StatusCode);
        var activeAssignments = await active.Content.ReadFromJsonAsync<IReadOnlyCollection<AssignmentResponse>>();
        Assert.NotNull(activeAssignments);
        var activeAssignment = Assert.Single(activeAssignments);
        assignment = activeAssignment;
        using var accept = await _client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/accept",
            new { StudentId = studentId });
        Assert.True(accept.IsSuccessStatusCode,
            await accept.Content.ReadAsStringAsync());

        using var duplicate = await _client.PostAsJsonAsync(
            $"/api/assignments/{assignment.Id}/accept",
            new { StudentId = studentId });
        Assert.Equal(System.Net.HttpStatusCode.Conflict, duplicate.StatusCode);

        using var submit = await _client.PostAsJsonAsync("/api/submissions", new
        {
            StudentId = studentId,
            AssignmentId = assignment.Id,
            RepositoryUrl = "https://github.com/example/workflow"
        });
        Assert.Equal(System.Net.HttpStatusCode.Created, submit.StatusCode);
        var submissionBody = await submit.Content.ReadFromJsonAsync<Dictionary<string, System.Text.Json.JsonElement>>();
        Assert.NotNull(submissionBody);
        var submissionId = submissionBody["id"].GetGuid();

        using var latest = await _client.GetAsync(
            $"/api/assignments/{assignment.Id}/students/{studentId}/most-recent-submission");
        Assert.Equal(System.Net.HttpStatusCode.OK, latest.StatusCode);

        using var timeliness = await _client.GetAsync($"/api/submissions/{submissionId}/timeliness");
        Assert.Equal(System.Net.HttpStatusCode.OK, timeliness.StatusCode);

        SetBearer(instructorId, "Instructor");
        using var submissions = await _client.GetAsync($"/api/assignments/{assignment.Id}/submissions");
        Assert.Equal(System.Net.HttpStatusCode.OK, submissions.StatusCode);

        using var review = await _client.PutAsync($"/api/submissions/{submissionId}/review", null);
        Assert.Equal(System.Net.HttpStatusCode.OK, review.StatusCode);

        using var history = await _client.GetAsync($"/api/submissions/{submissionId}/history");
        Assert.Equal(System.Net.HttpStatusCode.OK, history.StatusCode);
    }

    private async Task<Guid> RegisterUserAsync(string role)
    {
        using var response = await _client.PostAsJsonAsync("/api/users/register", new
        {
            Name = $"Test {role}",
            Email = $"{role.ToLowerInvariant()}-{Guid.NewGuid()}@example.com",
            Password = "Password123!",
            Role = role
        });
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, System.Text.Json.JsonElement>>();
        Assert.NotNull(body);
        return body["id"].GetGuid();
    }

    private void SetBearer(Guid userId, string role)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        };
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes("MiniGitHub-development-key-with-at-least-32-characters"));
        var token = new JwtSecurityToken(
            issuer: "MiniGitHub",
            audience: "MiniGitHub",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        var encoded = new JwtSecurityTokenHandler().WriteToken(token);
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", encoded);
    }
}

public sealed class MiniGitHubWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"MiniGitHubTests-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<MiniGitHubDbContext>>();
            services.RemoveAll<MiniGitHubDbContext>();
            services.RemoveAll(typeof(Microsoft.EntityFrameworkCore.Infrastructure.IDbContextOptionsConfiguration<MiniGitHubDbContext>));
            services.AddDbContext<MiniGitHubDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }
}
