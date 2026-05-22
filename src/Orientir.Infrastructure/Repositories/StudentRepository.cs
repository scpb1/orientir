using System;
using Microsoft.EntityFrameworkCore;
using Orientir.Application.Interfaces;
using Orientir.Application.Students.DTOs;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;
using Orientir.Infrastructure.Data;

namespace Orientir.Infrastructure.Repositories;

/// <summary>
/// Реализация <see cref="IStudentRepository"/> через EF Core + PostgreSQL.
/// </summary>
/// <remarks>
/// Фильтрация по классу:
/// Поскольку «текущий класс» — вычисляемое свойство, в запросе реконструируем
/// ожидаемый год поступления из номера класса, чтобы фильтр попал в SQL.
/// </remarks>
internal sealed class StudentRepository(AppDbContext db) : IStudentRepository
{
    /// <inheritdoc/>
    public async Task<(IReadOnlyList<User> Items, int TotalCount)> GetListAsync(
        StudentListFilter filter,
        int? psychologistUserIdForFavoriteFilter,
        CancellationToken ct = default)
    {
        var query = db.Users
            .Include(u => u.Student)
            .Where(u => u.Role == UserRole.Student && u.Student != null);

        if (filter.OnlyFavorites)
        {
            if (!psychologistUserIdForFavoriteFilter.HasValue)
                throw new ArgumentException("Для фильтра избранного укажите психолога.");

            query = query.Where(u => db.PsychologistStudentBookmarks.Any(b =>
                b.PsychologistUserId == psychologistUserIdForFavoriteFilter.Value &&
                b.StudentUserId == u.Id &&
                b.IsFavorite));
        }

        // Поиск по ФИО
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim().ToLower();
            query = query.Where(u => u.FullName.ToLower().Contains(search));
        }

        // Фильтр по полу
        if (filter.Gender.HasValue)
            query = query.Where(u => u.Student!.Gender == filter.Gender.Value);

        // Фильтр по возрасту
        if (filter.AgeFrom.HasValue || filter.AgeTo.HasValue)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            if (filter.AgeFrom.HasValue)
            {
                // Студент должен быть не младше AgeFrom лет
                // Это значит, что его ДР должна быть не позже чем (сегодня - AgeFrom лет)
                var maxBirth = today.AddYears(-filter.AgeFrom.Value);
                query = query.Where(u => u.Student!.BirthDate <= maxBirth);
            }

            if (filter.AgeTo.HasValue)
            {
                // Студент должен быть не старше AgeTo лет
                // Это значит, что его ДР должна быть не раньше чем (сегодня - AgeTo лет - 1 день)
                // Например, если AgeTo=18 и сегодня 2026-05-08, то минимальная ДР = 2007-05-09
                var minBirth = today.AddYears(-filter.AgeTo.Value).AddDays(-1);
                query = query.Where(u => u.Student!.BirthDate > minBirth);
            }
        }

        // Фильтр по классу вида «5А», «10Б»
        if (!string.IsNullOrWhiteSpace(filter.ClassFilter))
        {
            var parsed = ParseClassFilter(filter.ClassFilter.Trim());
            if (parsed.HasValue)
            {
                var (classNumber, letter) = parsed.Value;
                var today       = DateOnly.FromDateTime(DateTime.Today);
                var academicYear = today.Month >= 9 ? today.Year : today.Year - 1;
                var expectedEnrollmentYear = academicYear - classNumber + 1;

                query = query.Where(u =>
                    u.Student!.EnrollmentYear == expectedEnrollmentYear &&
                    u.Student.ClassLetter     == letter);
            }
        }

        var totalCount = await query.CountAsync(ct);

        // Сортировка
        query = filter.SortBy switch
        {
            StudentSortBy.ClassDesc => query.OrderByDescending(u => u.Student!.EnrollmentYear)
                                            .ThenBy(u => u.Student!.ClassLetter),
            StudentSortBy.AgeAsc    => query.OrderByDescending(u => u.Student!.BirthDate),
            StudentSortBy.AgeDesc   => query.OrderBy(u => u.Student!.BirthDate),
            _                       => query.OrderBy(u => u.Student!.EnrollmentYear)
                                            .ThenBy(u => u.Student!.ClassLetter),
        };

        // Пагинация
        var page = Math.Max(1, filter.Page);
        var pageSize = Math.Clamp(filter.PageSize, 1, 200);
        var skip = (page - 1) * pageSize;

        var items = await query
            .Skip(skip)
            .Take(pageSize)
            .AsNoTracking()
            .ToListAsync(ct);

        return (items, totalCount);
    }

    /// <inheritdoc/>
    public Task<User?> GetByIdAsync(int id, CancellationToken ct = default) =>
        db.Users
          .Include(u => u.Student)
          .FirstOrDefaultAsync(u => u.Id == id && u.Role == UserRole.Student, ct);

    /// <inheritdoc/>
    public Task<int> CountAsync(CancellationToken ct = default) =>
        db.Users.CountAsync(u => u.Role == UserRole.Student, ct);

    /// <inheritdoc/>
    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var user = await db.Users.FindAsync([id], ct);
        if (user is null) return;

        db.Users.Remove(user);
        await db.SaveChangesAsync(ct);
    }

    /// <inheritdoc/>
    public async Task DeleteManyAsync(IEnumerable<int> ids, CancellationToken ct = default)
    {
        var idList = ids.ToList();
        if (idList.Count == 0) return;

        await db.Users
            .Where(u => idList.Contains(u.Id) && u.Role == UserRole.Student)
            .ExecuteDeleteAsync(ct);
    }

    // ── Вспомогательные методы ──────────────────────────────────────────────

    /// <summary>
    /// Разбирает строку вида «5А» или «10б» в (classNumber, letter).
    /// Возвращает null при неверном формате.
    /// </summary>
    public Task<bool> DuplicateProfileExistsAsync(
        string fullName,
        DateOnly birthDate,
        int enrollmentYear,
        char classLetter,
        CancellationToken ct = default)
    {
        var normalizedFullName = fullName.Trim().ToLower();
        var normalizedLetter = char.ToUpperInvariant(classLetter);

        return db.Users.AnyAsync(
            u => u.Role == UserRole.Student
                && u.Student != null
                && u.FullName.ToLower() == normalizedFullName
                && u.Student.BirthDate == birthDate
                && u.Student.EnrollmentYear == enrollmentYear
                && u.Student.ClassLetter == normalizedLetter,
            ct);
    }

    private static (int ClassNumber, char Letter)? ParseClassFilter(string classFilter)
    {
        if (classFilter.Length < 2) return null;

        var letterChar = char.ToUpper(classFilter[^1]);
        var numberPart = classFilter[..^1];

        if (!int.TryParse(numberPart, out var classNumber) || classNumber < 1 || classNumber > 11)
            return null;

        if (!char.IsLetter(letterChar))
            return null;

        return (classNumber, letterChar);
    }
}
