using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Sessions.DTOs;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;

namespace Orientir.Application.Sessions.Queries;

/// <summary>
/// Поиск теста по коду доступа с проверкой доступности для текущего учащегося.
/// </summary>
public record FindTestByCodeQuery(int StudentId, string Code) : IRequest<SessionLookupResultDto>;

internal sealed class FindTestByCodeQueryHandler(
    ITestSessionRepository sessionRepository,
    IUserRepository userRepository)
    : IRequestHandler<FindTestByCodeQuery, SessionLookupResultDto>
{
    public async Task<SessionLookupResultDto> Handle(FindTestByCodeQuery request, CancellationToken ct)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        var test = await sessionRepository.GetTestByAccessCodeAsync(normalizedCode, ct)
            ?? throw new NotFoundException("Тест", normalizedCode);

        var student = await GetStudentAsync(request.StudentId, ct);

        if (student.CurrentAge < test.MinAge || student.CurrentAge > test.MaxAge)
        {
            return new SessionLookupResultDto(
                false,
                "age",
                test.Id,
                test.Name,
                test.Description,
                test.Questions.Count);
        }

        if (test.Gender != Gender.Any && test.Gender != student.Gender)
        {
            return new SessionLookupResultDto(
                false,
                "gender",
                test.Id,
                test.Name,
                test.Description,
                test.Questions.Count);
        }

        return new SessionLookupResultDto(
            true,
            null,
            test.Id,
            test.Name,
            test.Description,
            test.Questions.Count);
    }

    private async Task<Student> GetStudentAsync(int studentId, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(studentId, ct);
        if (user is { Role: UserRole.Student, Student: not null })
            return user.Student;

        throw new NotFoundException("Учащийся", studentId);
    }
}
