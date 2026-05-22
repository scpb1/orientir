using Microsoft.EntityFrameworkCore;
using Orientir.Application.Interfaces;
using Orientir.Application.Results.DTOs;
using Orientir.Domain.Entities;
using Orientir.Infrastructure.Data;

namespace Orientir.Infrastructure.Repositories;

/// <summary>
/// Репозиторий сессий тестирования на EF Core.
/// </summary>
internal sealed class TestSessionRepository(AppDbContext db) : ITestSessionRepository
{
    public Task<Test?> GetTestByAccessCodeAsync(string accessCode, CancellationToken ct = default)
    {
        var normalizedCode = accessCode.Trim().ToUpperInvariant();

        return db.Tests
            .AsNoTracking()
            .Include(test => test.Questions)
            .FirstOrDefaultAsync(test => test.AccessCode == normalizedCode, ct);
    }

    public Task<Test?> GetTestByIdAsync(int testId, CancellationToken ct = default) =>
        db.Tests
            .AsNoTracking()
            .FirstOrDefaultAsync(test => test.Id == testId, ct);

    public async Task<TestSession> CreateAsync(TestSession session, CancellationToken ct = default)
    {
        db.TestSessions.Add(session);
        await db.SaveChangesAsync(ct);
        return session;
    }

    public Task<TestSession?> GetSessionByIdAsync(int sessionId, int studentId, CancellationToken ct = default) =>
        db.TestSessions
            .Include(session => session.Test)
                .ThenInclude(test => test.Questions)
            .FirstOrDefaultAsync(session => session.Id == sessionId && session.StudentId == studentId, ct);

    public async Task DeleteAsync(TestSession session, CancellationToken ct = default)
    {
        db.TestSessions.Remove(session);
        await db.SaveChangesAsync(ct);
    }

    public Task<Question?> GetQuestionByNumberAsync(int sessionId, int studentId, int questionNumber, CancellationToken ct = default) =>
        db.Questions
            .AsNoTracking()
            .Include(question => question.AnswerOptions)
            .Where(question => question.Test.TestSessions.Any(session => session.Id == sessionId && session.StudentId == studentId))
            .FirstOrDefaultAsync(question => question.Number == questionNumber, ct);

    public Task<bool> AnswerOptionBelongsToQuestionAsync(int answerOptionId, int questionId, CancellationToken ct = default) =>
        db.AnswerOptions.AnyAsync(option => option.Id == answerOptionId && option.QuestionId == questionId, ct);

    public Task<SessionAnswer?> GetAnswerAsync(int sessionId, int questionId, CancellationToken ct = default) =>
        db.SessionAnswers.FirstOrDefaultAsync(
            answer => answer.SessionId == sessionId && answer.QuestionId == questionId,
            ct);

    public async Task SaveAnswerAsync(SessionAnswer answer, CancellationToken ct = default)
    {
        if (answer.Id == 0)
            db.SessionAnswers.Add(answer);
        else
            db.SessionAnswers.Update(answer);

        await db.SaveChangesAsync(ct);
    }

    public Task<TestSession?> GetSessionForFinishAsync(int sessionId, int studentId, CancellationToken ct = default) =>
        db.TestSessions
            .AsSplitQuery()
            .Include(session => session.Test)
                .ThenInclude(test => test.TestKeys)
            .Include(session => session.Test)
                .ThenInclude(test => test.Questions)
                    .ThenInclude(question => question.AnswerOptions)
                        .ThenInclude(option => option.Scale)
            .Include(session => session.Student)
                .ThenInclude(student => student.Student)
            .Include(session => session.SessionAnswers)
            .Include(session => session.ScaleScores)
            .FirstOrDefaultAsync(session => session.Id == sessionId && session.StudentId == studentId, ct);

    public Task<TestSession?> GetResultByIdAsync(int sessionId, int ownerId, CancellationToken ct = default) =>
        db.TestSessions
            .AsNoTracking()
            .AsSplitQuery()
            .Include(session => session.Test)
                .ThenInclude(test => test.TestKeys)
            .Include(session => session.Test)
                .ThenInclude(test => test.Questions)
                    .ThenInclude(question => question.AnswerOptions)
                        .ThenInclude(option => option.Scale)
            .Include(session => session.Student)
                .ThenInclude(student => student.Student)
            .Include(session => session.SessionAnswers)
                .ThenInclude(answer => answer.AnswerOption)
            .Include(session => session.ScaleScores)
                .ThenInclude(score => score.Scale)
            .FirstOrDefaultAsync(
                session => session.Id == sessionId &&
                           session.FinishedAt != null &&
                           session.Test.OwnerId == ownerId,
                ct);

    public async Task<(IReadOnlyList<TestSession> Items, int TotalCount)> GetResultsAsync(
        int ownerId,
        ResultListFilter filter,
        CancellationToken ct = default)
    {
        var query = db.TestSessions
            .Include(session => session.Test)
            .Include(session => session.Student)
                .ThenInclude(student => student.Student)
            .Where(session => session.FinishedAt != null && session.Test.OwnerId == ownerId);

        if (filter.OnlyUnreviewed)
            query = query.Where(session => !session.IsChecked);

        if (filter.TestId.HasValue)
            query = query.Where(session => session.TestId == filter.TestId.Value);

        if (filter.Gender.HasValue)
            query = query.Where(session => session.Student.Student!.Gender == filter.Gender.Value);

        if (filter.AgeFrom.HasValue || filter.AgeTo.HasValue)
        {
            var today = DateOnly.FromDateTime(DateTime.Today);

            if (filter.AgeFrom.HasValue)
            {
                var maxBirth = today.AddYears(-filter.AgeFrom.Value);
                query = query.Where(session => session.Student.Student!.BirthDate <= maxBirth);
            }

            if (filter.AgeTo.HasValue)
            {
                var minBirth = today.AddYears(-filter.AgeTo.Value - 1).AddDays(1);
                query = query.Where(session => session.Student.Student!.BirthDate >= minBirth);
            }
        }

        if (!string.IsNullOrWhiteSpace(filter.ClassFilter))
        {
            var parsed = ParseClassFilter(filter.ClassFilter.Trim());
            if (parsed.HasValue)
            {
                var (classNumber, letter) = parsed.Value;
                var today = DateOnly.FromDateTime(DateTime.Today);
                var academicYear = today.Month >= 9 ? today.Year : today.Year - 1;
                var expectedEnrollmentYear = academicYear - classNumber + 1;

                query = query.Where(session =>
                    session.Student.Student!.EnrollmentYear == expectedEnrollmentYear &&
                    session.Student.Student.ClassLetter == letter);
            }
        }

        var totalCount = await query.CountAsync(ct);

        query = filter.SortBy switch
        {
            ResultSortBy.OldFirst => query.OrderBy(session => session.FinishedAt),
            ResultSortBy.ClassAsc => query.OrderByDescending(session => session.Student.Student!.EnrollmentYear)
                                           .ThenBy(session => session.Student.Student!.ClassLetter)
                                           .ThenByDescending(session => session.FinishedAt),
            ResultSortBy.ClassDesc => query.OrderBy(session => session.Student.Student!.EnrollmentYear)
                                            .ThenBy(session => session.Student.Student!.ClassLetter)
                                            .ThenByDescending(session => session.FinishedAt),
            ResultSortBy.AgeAsc => query.OrderByDescending(session => session.Student.Student!.BirthDate)
                                         .ThenByDescending(session => session.FinishedAt),
            ResultSortBy.AgeDesc => query.OrderBy(session => session.Student.Student!.BirthDate)
                                          .ThenByDescending(session => session.FinishedAt),
            _ => query.OrderByDescending(session => session.FinishedAt)
        };

        var items = await query
            .AsNoTracking()
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public Task<int> CountUnreviewedResultsAsync(int ownerId, CancellationToken ct = default) =>
        db.TestSessions.CountAsync(
            session => session.FinishedAt != null &&
                       !session.IsChecked &&
                       session.Test.OwnerId == ownerId,
            ct);

    public async Task<IReadOnlyList<TestSession>> GetSupportNeededResultsAsync(
        int ownerId,
        bool onlyUnreviewed = true,
        CancellationToken ct = default)
    {
        var query = db.TestSessions
            .AsNoTracking()
            .AsSplitQuery()
            .Include(session => session.Test)
                .ThenInclude(test => test.TestKeys)
            .Include(session => session.Test)
                .ThenInclude(test => test.Questions)
                    .ThenInclude(question => question.AnswerOptions)
                        .ThenInclude(option => option.Scale)
            .Include(session => session.Student)
                .ThenInclude(student => student.Student)
            .Include(session => session.SessionAnswers)
                .ThenInclude(answer => answer.AnswerOption)
            .Include(session => session.ScaleScores)
                .ThenInclude(score => score.Scale)
            .Where(session => session.FinishedAt != null && session.Test.OwnerId == ownerId);

        if (onlyUnreviewed)
            query = query.Where(session => !session.IsChecked);

        return await query
            .OrderByDescending(session => session.FinishedAt)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TestSession>> GetFinishedSessionsForOwnerAsync(int ownerId, CancellationToken ct = default)
    {
        return await db.TestSessions
            .AsNoTracking()
            .AsSplitQuery()
            .Include(session => session.Test)
                .ThenInclude(test => test.TestKeys)
            .Include(session => session.Test)
                .ThenInclude(test => test.Questions)
                    .ThenInclude(question => question.AnswerOptions)
                        .ThenInclude(option => option.Scale)
            .Include(session => session.Student)
                .ThenInclude(student => student.Student)
            .Include(session => session.SessionAnswers)
                .ThenInclude(answer => answer.AnswerOption)
            .Include(session => session.ScaleScores)
                .ThenInclude(score => score.Scale)
            .Where(session => session.FinishedAt != null &&
                              session.Test.OwnerId == ownerId)
            .OrderByDescending(session => session.FinishedAt)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<string, Scale>> GetScalesByCodesAsync(
        IEnumerable<string> codes,
        CancellationToken ct = default)
    {
        var normalizedCodes = codes
            .Select(code => code.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return await db.Scales
            .Where(scale => normalizedCodes.Contains(scale.Code))
            .ToDictionaryAsync(scale => scale.Code, StringComparer.OrdinalIgnoreCase, ct);
    }

    public async Task FinishAsync(
        TestSession session,
        IReadOnlyCollection<ScaleScore> scaleScores,
        DateTime finishedAt,
        CancellationToken ct = default)
    {
        // Используем транзакцию для атомарности операции
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            db.ScaleScores.RemoveRange(session.ScaleScores);
            session.ScaleScores.Clear();

            foreach (var scaleScore in scaleScores)
                session.ScaleScores.Add(scaleScore);

            session.FinishedAt = finishedAt;
            await db.SaveChangesAsync(ct);

            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<bool> SetCheckedAsync(int sessionId, int ownerId, bool isChecked, CancellationToken ct = default)
    {
        var session = await db.TestSessions
            .Include(item => item.Test)
            .FirstOrDefaultAsync(
                item => item.Id == sessionId &&
                        item.FinishedAt != null &&
                        item.Test.OwnerId == ownerId,
                ct);

        if (session is null)
            return false;

        session.IsChecked = isChecked;
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static (int ClassNumber, char Letter)? ParseClassFilter(string classFilter)
    {
        if (classFilter.Length < 2)
            return null;

        var letterChar = char.ToUpper(classFilter[^1]);
        var numberPart = classFilter[..^1];

        if (!int.TryParse(numberPart, out var classNumber) || classNumber is < 1 or > 11)
            return null;

        if (!char.IsLetter(letterChar))
            return null;

        return (classNumber, letterChar);
    }
}
