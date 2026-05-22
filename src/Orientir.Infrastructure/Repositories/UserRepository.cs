using Microsoft.EntityFrameworkCore;
using Orientir.Application.Interfaces;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;
using Orientir.Infrastructure.Data;

namespace Orientir.Infrastructure.Repositories;

/// <summary>
/// Реализация <see cref="IUserRepository"/> через EF Core + PostgreSQL.
/// </summary>
internal sealed class UserRepository(AppDbContext db) : IUserRepository
{
    /// <inheritdoc/>
    public Task<User?> GetByLoginAsync(string login, CancellationToken ct = default) =>
        db.Users
          .Include(u => u.Student)
          .FirstOrDefaultAsync(u => u.Login == login, ct);

    /// <inheritdoc/>
    public Task<User?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Users
          .Include(u => u.Student)
          .FirstOrDefaultAsync(u => u.Id == id, ct);

    /// <inheritdoc/>
    public async Task<User> CreateAsync(User user, CancellationToken ct = default)
    {
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);
        return user;
    }

    /// <inheritdoc/>
    public async Task UpdateAsync(User user, CancellationToken ct = default)
    {
        db.Users.Update(user);
        await db.SaveChangesAsync(ct);
    }

    /// <inheritdoc/>
    public Task<bool> AnyPsychologistExistsAsync(CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.Role == UserRole.Psychologist, ct);
}
