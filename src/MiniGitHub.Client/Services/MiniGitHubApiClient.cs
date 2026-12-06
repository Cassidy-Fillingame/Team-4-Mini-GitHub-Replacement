using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.JSInterop;
using MiniGitHub.Contracts;

namespace MiniGitHub.Client;

public sealed class MiniGitHubApiClient(HttpClient httpClient, IJSRuntime jsRuntime, JwtAuthenticationStateProvider authenticationStateProvider)
{
    private const string TokenKey = "minigithub.auth.token";

    public async Task RegisterAsync(RegisterUserRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("/api/users/register", request, cancellationToken);
        await EnsureSuccessAsync(response);
    }

    public async Task LogoutAsync()
    {
        httpClient.DefaultRequestHeaders.Authorization = null;
        await authenticationStateProvider.LogoutAsync();
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.PostAsJsonAsync("/api/auth/login", request, cancellationToken);
        await EnsureSuccessAsync(response);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The API returned an invalid login response.");
        await jsRuntime.InvokeVoidAsync("localStorage.setItem", cancellationToken, TokenKey, auth.Token);
        await jsRuntime.InvokeVoidAsync("localStorage.setItem", cancellationToken, "minigithub.auth.role", auth.Role.ToString());
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        await authenticationStateProvider.NotifyUserAuthenticatedAsync(auth);
        return auth;
    }

    public async Task<IReadOnlyCollection<AssignmentResponse>> GetActiveAssignmentsAsync(CancellationToken cancellationToken = default)
    {
        await ApplyTokenAsync();
        return await httpClient.GetFromJsonAsync<IReadOnlyCollection<AssignmentResponse>>("/api/assignments", cancellationToken)
            ?? [];
    }

    public async Task CreateAssignmentAsync(CreateAssignmentRequest request, CancellationToken cancellationToken = default)
    {
        await ApplyTokenAsync();
        using var response = await httpClient.PostAsJsonAsync("/api/assignments", request, cancellationToken);
        await EnsureSuccessAsync(response);
    }

    public async Task AcceptAsync(Guid assignmentId, Guid studentId, CancellationToken cancellationToken = default)
    {
        await ApplyTokenAsync();
        using var response = await httpClient.PostAsJsonAsync($"/api/assignments/{assignmentId}/accept",
            new AcceptAssignmentRequest(studentId), cancellationToken);
        await EnsureSuccessAsync(response);
    }

    public async Task SubmitAsync(Guid studentId, Guid assignmentId, string repositoryUrl, CancellationToken cancellationToken = default)
    {
        await ApplyTokenAsync();
        using var response = await httpClient.PostAsJsonAsync("/api/submissions",
            new SubmissionRequest(studentId, assignmentId, repositoryUrl), cancellationToken);
        await EnsureSuccessAsync(response);
    }

    public async Task<IReadOnlyCollection<SubmissionResponse>> GetSubmissionsAsync(Guid assignmentId, CancellationToken cancellationToken = default)
    {
        await ApplyTokenAsync();
        return await httpClient.GetFromJsonAsync<IReadOnlyCollection<SubmissionResponse>>(
            $"/api/assignments/{assignmentId}/submissions", cancellationToken) ?? [];
    }

    public async Task ReviewAsync(Guid submissionId, CancellationToken cancellationToken = default)
    {
        await ApplyTokenAsync();
        using var response = await httpClient.PutAsync($"/api/submissions/{submissionId}/review", null, cancellationToken);
        await EnsureSuccessAsync(response);
    }

    public async Task<IReadOnlyCollection<SubmissionEventResponse>> GetHistoryAsync(Guid submissionId, CancellationToken cancellationToken = default)
    {
        await ApplyTokenAsync();
        return await httpClient.GetFromJsonAsync<IReadOnlyCollection<SubmissionEventResponse>>(
            $"/api/submissions/{submissionId}/history", cancellationToken) ?? [];
    }

    public async Task<SubmissionResponse?> GetMostRecentSubmissionAsync(Guid studentId, Guid assignmentId, CancellationToken cancellationToken = default)
    {
        await ApplyTokenAsync();
        using var response = await httpClient.GetAsync(
            $"/api/assignments/{assignmentId}/students/{studentId}/most-recent-submission", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<SubmissionResponse>(cancellationToken: cancellationToken);
    }

    public async Task<TimelinessResponse?> GetTimelinessAsync(Guid submissionId, CancellationToken cancellationToken = default)
    {
        await ApplyTokenAsync();
        using var response = await httpClient.GetAsync($"/api/submissions/{submissionId}/timeliness", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<TimelinessResponse>(cancellationToken: cancellationToken);
    }

    private async Task ApplyTokenAsync()
    {
        var token = await jsRuntime.InvokeAsync<string?>("localStorage.getItem", TokenKey);
        if (!string.IsNullOrWhiteSpace(token))
        {
            httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
        {
            var message = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(message)
                ? $"Request failed with status {(int)response.StatusCode}."
                : message);
        }
    }
}
