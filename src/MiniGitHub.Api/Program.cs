using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MiniGitHub.Application;
using MiniGitHub.Contracts;
using MiniGitHub.Data;
using MiniGitHub.Data.Repositories;
using MiniGitHub.Domain;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddCors(options =>
{
    options.AddPolicy("BlazorClient", policy =>
        policy.WithOrigins(
                "https://localhost:7282",
                "http://localhost:5117")
            .AllowAnyHeader()
            .AllowAnyMethod());
});
builder.Services.AddDbContext<MiniGitHubDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("MiniGitHub")
        ?? builder.Configuration.GetConnectionString("minigithub")
        ?? "Host=localhost;Database=minigithub;Username=minigithub;Password=minigithub"));

builder.Services
    .AddIdentity<IdentityUser<Guid>, IdentityRole<Guid>>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<MiniGitHubDbContext>()
    .AddDefaultTokenProviders();

var jwtKey = builder.Configuration["Jwt:Key"] ?? "MiniGitHub-development-key-with-at-least-32-characters";
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "MiniGitHub",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "MiniGitHub",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAssignmentRepository, AssignmentRepository>();
builder.Services.AddScoped<IAcceptanceRepository, AcceptanceRepository>();
builder.Services.AddScoped<ISubmissionRepository, SubmissionRepository>();
builder.Services.AddScoped<TimelinessCalculator>();

var app = builder.Build();

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors("BlazorClient");
app.UseAuthentication();
app.UseAuthorization();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<MiniGitHubDbContext>();
    if (!app.Environment.IsEnvironment("Testing"))
    {
        await db.Database.MigrateAsync();
    }

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
    foreach (var roleName in new[] { nameof(UserRole.Student), nameof(UserRole.Instructor) })
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
        }
    }
}

var api = app.MapGroup("/api");

api.MapPost("/users/register", async (
    RegisterUserRequest request,
    IUserRepository users,
    UserManager<IdentityUser<Guid>> identityUsers,
    RoleManager<IdentityRole<Guid>> roleManager,
    CancellationToken cancellationToken) =>
{
    if (!Enum.IsDefined(request.Role))
    {
        return Results.BadRequest(new { message = "Role must be Instructor or Student." });
    }

    if (await identityUsers.FindByEmailAsync(request.Email) is not null)
    {
        return Results.BadRequest(new { message = "A user with this email already exists." });
    }

    var identityId = Guid.NewGuid();
    var identityUser = new IdentityUser<Guid>
    {
        Id = identityId,
        UserName = request.Email,
        Email = request.Email,
        EmailConfirmed = true
    };
    var createResult = await identityUsers.CreateAsync(identityUser, request.Password);
    if (!createResult.Succeeded)
    {
        return Results.BadRequest(new { message = "Registration failed.", errors = createResult.Errors.Select(error => error.Description) });
    }

    var roleName = request.Role.ToString();
    if (!await roleManager.RoleExistsAsync(roleName))
    {
        var roleCreateResult = await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
        if (!roleCreateResult.Succeeded)
        {
            return Results.BadRequest(new
            {
                message = "Registration failed because the role could not be initialized.",
                errors = roleCreateResult.Errors.Select(error => error.Description)
            });
        }
    }

    await identityUsers.AddToRoleAsync(identityUser, roleName);
    var domainUser = new User(identityId, request.Name, request.Email, request.Role);
    await users.AddAsync(domainUser, cancellationToken);
    await users.SaveChangesAsync(cancellationToken);
    return Results.Created($"/api/users/{identityId}", new { id = identityId, role = request.Role });
}).AllowAnonymous();

api.MapPost("/auth/login", async (
    LoginRequest request,
    UserManager<IdentityUser<Guid>> identityUsers,
    IConfiguration configuration) =>
{
    var identityUser = await identityUsers.FindByEmailAsync(request.Email);
    if (identityUser is null || !await identityUsers.CheckPasswordAsync(identityUser, request.Password))
    {
        return Results.Unauthorized();
    }

    var roles = await identityUsers.GetRolesAsync(identityUser);
    var claims = new List<Claim>
    {
        new(JwtRegisteredClaimNames.Sub, identityUser.Id.ToString()),
        new(JwtRegisteredClaimNames.Email, identityUser.Email ?? string.Empty)
    };
    claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"] ?? "MiniGitHub-development-key-with-at-least-32-characters"));
    var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
    var token = new JwtSecurityToken(
        issuer: configuration["Jwt:Issuer"] ?? "MiniGitHub",
        audience: configuration["Jwt:Audience"] ?? "MiniGitHub",
        claims: claims,
        expires: DateTime.UtcNow.AddHours(8),
        signingCredentials: credentials);
    var role = Enum.TryParse<UserRole>(roles.FirstOrDefault(), out var parsedRole) ? parsedRole : UserRole.Student;
    return Results.Ok(new AuthResponse(new JwtSecurityTokenHandler().WriteToken(token), identityUser.Email ?? string.Empty, role));
}).AllowAnonymous();

api.MapPost("/assignments", async (
    CreateAssignmentRequest request,
    IAssignmentRepository assignments,
    CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Description))
    {
        return Results.BadRequest(new { message = "Name and Description are required." });
    }

    if (request.DueDate == default)
    {
        return Results.BadRequest(new { message = "Due Date must be a valid date." });
    }

    var assignment = new Assignment(Guid.NewGuid(), request.Name, request.Description, request.DueDate);
    await assignments.AddAsync(assignment, cancellationToken);
    await assignments.SaveChangesAsync(cancellationToken);
    return Results.Created($"/api/assignments/{assignment.AssignmentId}",
        new AssignmentResponse(assignment.AssignmentId, assignment.Name, assignment.Description, assignment.DueDate));
}).RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Instructor)));

api.MapGet("/assignments", async (IAssignmentRepository assignments, CancellationToken cancellationToken) =>
{
    var active = await assignments.GetActiveAsync(cancellationToken);
    return Results.Ok(active.Select(assignment =>
        new AssignmentResponse(assignment.AssignmentId, assignment.Name, assignment.Description, assignment.DueDate)));
}).RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Student), nameof(UserRole.Instructor)));

api.MapPost("/assignments/{assignmentId:guid}/accept", async (
    Guid assignmentId,
    AcceptAssignmentRequest request,
    ClaimsPrincipal principal,
    IAssignmentRepository assignments,
    IAcceptanceRepository acceptances,
    IUserRepository users,
    CancellationToken cancellationToken) =>
{
    var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
    if (!Guid.TryParse(subject, out var authenticatedStudentId) || authenticatedStudentId != request.StudentId)
    {
        return Results.Forbid();
    }

    var assignment = await assignments.FindByIdAsync(assignmentId, cancellationToken);
    if (assignment is null)
    {
        return Results.NotFound(new { message = "Assignment not found." });
    }

    var student = await users.FindByIdAsync(request.StudentId, cancellationToken);
    if (student is null || student.Role != UserRole.Student)
    {
        return Results.BadRequest(new { message = "A valid Student ID is required." });
    }

    if (await acceptances.ExistsAsync(request.StudentId, assignmentId, cancellationToken))
    {
        return Results.Conflict(new { message = "This assignment is already accepted." });
    }

    await acceptances.AddAsync(new AssignmentAcceptance(Guid.NewGuid(), request.StudentId, assignmentId), cancellationToken);
    await acceptances.SaveChangesAsync(cancellationToken);
    return Results.Ok(new { message = "Assignment accepted successfully." });
}).RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Student)));

api.MapPost("/submissions", async (
    SubmissionRequest request,
    ClaimsPrincipal principal,
    IAssignmentRepository assignments,
    IUserRepository users,
    ISubmissionRepository submissions,
    CancellationToken cancellationToken) =>
{
    var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
    if (!Guid.TryParse(subject, out var authenticatedStudentId) || authenticatedStudentId != request.StudentId)
    {
        return Results.Forbid();
    }

    if (!Uri.TryCreate(request.RepositoryUrl, UriKind.Absolute, out var uri)
        || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
    {
        return Results.BadRequest(new { message = "Repository URL must be a valid HTTP or HTTPS URL." });
    }

    if (await assignments.FindByIdAsync(request.AssignmentId, cancellationToken) is null)
    {
        return Results.NotFound(new { message = "Assignment not found." });
    }

    var student = await users.FindByIdAsync(request.StudentId, cancellationToken);
    if (student is null || student.Role != UserRole.Student)
    {
        return Results.BadRequest(new { message = "A valid Student ID is required." });
    }

    var submission = new Submission(Guid.NewGuid(), request.StudentId, request.AssignmentId, uri.AbsoluteUri);
    await submissions.AddAsync(submission, cancellationToken);
    await submissions.SaveChangesAsync(cancellationToken);
    return Results.Created($"/api/submissions/{submission.SubmissionId}",
        new SubmissionResponse(submission.SubmissionId, submission.StudentId, submission.AssignmentId, student.Name,
            submission.RepositoryUrl, submission.SubmittedAt, submission.Status));
}).RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Student)));

api.MapGet("/assignments/{assignmentId:guid}/submissions", async (
    Guid assignmentId,
    ISubmissionRepository submissions,
    IUserRepository users,
    CancellationToken cancellationToken) =>
{
    var records = await submissions.GetByAssignmentAsync(assignmentId, cancellationToken);
    var responses = new List<SubmissionResponse>();
    foreach (var submission in records)
    {
        var student = await users.FindByIdAsync(submission.StudentId, cancellationToken);
        responses.Add(new SubmissionResponse(submission.SubmissionId, submission.StudentId, submission.AssignmentId,
            student?.Name ?? "Unknown student", submission.RepositoryUrl, submission.SubmittedAt, submission.Status));
    }
    return Results.Ok(responses);
}).RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Instructor)));

api.MapGet("/assignments/{assignmentId:guid}/students/{studentId:guid}/most-recent-submission", async (
    Guid assignmentId,
    Guid studentId,
    ClaimsPrincipal principal,
    ISubmissionRepository submissions,
    IUserRepository users,
    CancellationToken cancellationToken) =>
{
    var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
    if (!Guid.TryParse(subject, out var authenticatedStudentId) || authenticatedStudentId != studentId)
    {
        return Results.Forbid();
    }

    var submission = await submissions.GetMostRecentAsync(studentId, assignmentId, cancellationToken);
    if (submission is null)
    {
        return Results.NotFound(new { message = "No submission found." });
    }

    var student = await users.FindByIdAsync(studentId, cancellationToken);
    return Results.Ok(new SubmissionResponse(submission.SubmissionId, submission.StudentId, submission.AssignmentId,
        student?.Name ?? "Unknown student", submission.RepositoryUrl, submission.SubmittedAt, submission.Status));
}).RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Student)));

api.MapPut("/submissions/{submissionId:guid}/review", async (
    Guid submissionId,
    ISubmissionRepository submissions,
    CancellationToken cancellationToken) =>
{
    var submission = await submissions.FindByIdAsync(submissionId, cancellationToken);
    if (submission is null)
    {
        return Results.NotFound(new { message = "Submission not found." });
    }

    var marked = await submissions.MarkReviewedAsync(submissionId, cancellationToken);
    if (!marked)
    {
        return Results.NotFound(new { message = "Submission not found." });
    }
    return Results.Ok(new { message = "Submission marked as Reviewed.", status = SubmissionStatus.Reviewed });
}).RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Instructor)));

api.MapGet("/submissions/{submissionId:guid}/history", async (
    Guid submissionId,
    ISubmissionRepository submissions,
    CancellationToken cancellationToken) =>
{
    var submission = await submissions.FindByIdAsync(submissionId, cancellationToken);
    if (submission is null)
    {
        return Results.NotFound(new { message = "Submission not found." });
    }

    var history = submission.Events
        .OrderBy(submissionEvent => submissionEvent.OccurredAt)
        .Select(submissionEvent =>
            new SubmissionEventResponse(submissionEvent.SubmissionEventId, submissionEvent.EventType, submissionEvent.OccurredAt));
    return Results.Ok(history);
}).RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Instructor)));

api.MapGet("/submissions/{submissionId:guid}/timeliness", async (
    Guid submissionId,
    ClaimsPrincipal principal,
    ISubmissionRepository submissions,
    IAssignmentRepository assignments,
    TimelinessCalculator timelinessCalculator,
    CancellationToken cancellationToken) =>
{
    var submission = await submissions.FindByIdAsync(submissionId, cancellationToken);
    if (submission is null)
    {
        return Results.NotFound(new { message = "Submission not found." });
    }

    var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
    if (!Guid.TryParse(subject, out var authenticatedStudentId) || authenticatedStudentId != submission.StudentId)
    {
        return Results.Forbid();
    }

    var assignment = await assignments.FindByIdAsync(submission.AssignmentId, cancellationToken);
    if (assignment is null)
    {
        return Results.NotFound(new { message = "Assignment not found." });
    }

    var status = timelinessCalculator.Calculate(submission.SubmittedAt, assignment.DueDate);
    return Results.Ok(new TimelinessResponse(status));
}).RequireAuthorization(policy => policy.RequireRole(nameof(UserRole.Student)));

app.Run();

public partial class Program;
