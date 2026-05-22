using Microsoft.EntityFrameworkCore;
using Orientir.Application.Interfaces;
using Orientir.Application.Students.DTOs;
using Orientir.Domain.Entities;
using Orientir.Infrastructure.Data;

namespace Orientir.Infrastructure.Repositories;

internal sealed class PsychologistStudentBookmarkRepository(AppDbContext db) : IPsychologistStudentBookmarkRepository
{
    public async Task<IReadOnlyDictionary<int, PsychologistBookmarkSnapshot>> GetForStudentsAsync(
        int psychologistUserId,
        IReadOnlyCollection<int> studentUserIds,
        CancellationToken ct = default)
    {
        if (studentUserIds.Count == 0)
            return new Dictionary<int, PsychologistBookmarkSnapshot>();

        var rows = await db.PsychologistStudentBookmarks
            .AsNoTracking()
            .Where(b => b.PsychologistUserId == psychologistUserId && studentUserIds.Contains(b.StudentUserId))
            .ToListAsync(ct);

        return rows.ToDictionary(
            b => b.StudentUserId,
            b => new PsychologistBookmarkSnapshot(b.IsFavorite, b.Note));
    }

    public async Task<PsychologistBookmarkSnapshot?> GetAsync(int psychologistUserId, int studentUserId, CancellationToken ct = default)
    {
        var row = await db.PsychologistStudentBookmarks
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.PsychologistUserId == psychologistUserId && b.StudentUserId == studentUserId,
                ct);

        return row is null ? null : new PsychologistBookmarkSnapshot(row.IsFavorite, row.Note);
    }

    public async Task UpsertAsync(
        int psychologistUserId,
        int studentUserId,
        bool? isFavorite,
        string? note,
        CancellationToken ct = default)
    {
        var existing = await db.PsychologistStudentBookmarks
            .FirstOrDefaultAsync(
                b => b.PsychologistUserId == psychologistUserId && b.StudentUserId == studentUserId,
                ct);

        if (existing is null)
        {
            if (isFavorite is null && note is null)
                return;

            db.PsychologistStudentBookmarks.Add(new PsychologistStudentBookmark
            {
                PsychologistUserId = psychologistUserId,
                StudentUserId      = studentUserId,
                IsFavorite         = isFavorite ?? false,
                Note               = NormalizeNote(note),
                UpdatedAt          = DateTime.UtcNow
            });
        }
        else
        {
            if (isFavorite.HasValue)
                existing.IsFavorite = isFavorite.Value;

            if (note is not null)
                existing.Note = NormalizeNote(note);

            existing.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(ct);
    }

    private static string? NormalizeNote(string? note) =>
        string.IsNullOrWhiteSpace(note) ? null : note.Trim();
}
