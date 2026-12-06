using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using MiniGitHub.Contracts;
using MiniGitHub.Domain;

namespace MiniGitHub.Client;

public sealed class JwtAuthenticationStateProvider(IJSRuntime jsRuntime) : AuthenticationStateProvider
{
    private const string TokenKey = "minigithub.auth.token";
    private const string RoleKey = "minigithub.auth.role";

    public Guid? CurrentUserId { get; private set; }

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await jsRuntime.InvokeAsync<string?>("localStorage.getItem", TokenKey);
        if (string.IsNullOrWhiteSpace(token))
        {
            CurrentUserId = null;
            return Anonymous();
        }

        try
        {
            var claims = ParseClaims(token);
            CurrentUserId = Guid.TryParse(claims.FirstOrDefault(claim => claim.Type == "sub")?.Value, out var id)
                ? id
                : null;
            return new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, "jwt")));
        }
        catch (JsonException)
        {
            await LogoutAsync();
            return Anonymous();
        }
    }

    public async Task NotifyUserAuthenticatedAsync(AuthResponse auth)
    {
        await jsRuntime.InvokeVoidAsync("localStorage.setItem", TokenKey, auth.Token);
        await jsRuntime.InvokeVoidAsync("localStorage.setItem", RoleKey, auth.Role.ToString());
        var claims = ParseClaims(auth.Token);
        CurrentUserId = Guid.TryParse(claims.FirstOrDefault(claim => claim.Type == "sub")?.Value, out var id)
            ? id
            : null;
        NotifyAuthenticationStateChanged(Task.FromResult(
            new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity(claims, "jwt")))));
    }

    public async Task LogoutAsync()
    {
        await jsRuntime.InvokeVoidAsync("localStorage.removeItem", TokenKey);
        await jsRuntime.InvokeVoidAsync("localStorage.removeItem", RoleKey);
        CurrentUserId = null;
        NotifyAuthenticationStateChanged(Task.FromResult(Anonymous()));
    }

    private static AuthenticationState Anonymous() =>
        new(new ClaimsPrincipal(new ClaimsIdentity()));

    private static IReadOnlyCollection<Claim> ParseClaims(string token)
    {
        var segments = token.Split('.');
        if (segments.Length < 2)
        {
            throw new JsonException("Invalid JWT.");
        }

        var payload = segments[1].Replace('-', '+').Replace('_', '/');
        payload = payload.PadRight(payload.Length + ((4 - payload.Length % 4) % 4), '=');
        using var document = JsonDocument.Parse(Convert.FromBase64String(payload));
        var claims = new List<Claim>();
        foreach (var property in document.RootElement.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.String)
            {
                var claimName = property.Name.EndsWith("/role", StringComparison.Ordinal)
                    ? ClaimTypes.Role
                    : property.Name;
                claims.Add(new Claim(claimName, property.Value.GetString() ?? string.Empty));
            }
        }
        return claims;
    }
}
