using Microsoft.EntityFrameworkCore;
using MiniGitHub.Application;
using MiniGitHub.Domain;

namespace MiniGitHub.Data.Repositories;

public sealed class UserRepository(MiniGitHubDbContext context) : IUserRepository
{
    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.DomainUsers.FirstOrDefaultAsync(user => user.UserId == id, cancellationToken);

    public Task<User?> FindByEmailAsync(string email, CancellationToken cancellationToken) =>
        context.DomainUsers.FirstOrDefaultAsync(user => user.Email == email, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken) =>
        await context.DomainUsers.AddAsync(user, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);
}
