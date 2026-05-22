using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Sessions.DTOs;
using Orientir.Domain.Entities;
using Orientir.Domain.Enums;

namespace Orientir.Application.Sessions.Commands;

/// <summary>
/// Команда начала прохождения теста текущим учащимся.
/// </summary>
public record StartSessionCommand(int TestId, int StudentId) : IRequest<StartSessionResponseDto>;

internal sealed class StartSessionCommandHandler(
    ITestSessionRepository sessionRepository,
    IUserRepository userRepository)
    : IRequestHandler<StartSessionCommand, StartSessionResponseDto>
{
    public async Task<StartSessionResponseDto> Handle(StartSessionCommand request, CancellationToken ct)
    {
        var test = await sessionRepository.GetTestByIdAsync(request.TestId, ct)
            ?? throw new NotFoundException("Тест", request.TestId);

        var student = await GetStudentAsync(request.StudentId, ct);
        EnsureEligibility(test, student);

        var session = new TestSession
        {
            TestId = test.Id,
            StudentId = request.StudentId,
            StartedAt = DateTime.UtcNow
        };

        await sessionRepository.CreateAsync(session, ct);
        return new StartSessionResponseDto(session.Id);
    }

    private static void EnsureEligibility(Test test, Student student)
    {
        if (student.CurrentAge < test.MinAge || student.CurrentAge > test.MaxAge)
            throw new AppException("Учащийся не подходит для этого теста по возрасту.");

        if (test.Gender != Gender.Any && test.Gender != student.Gender)
            throw new AppException("Учащийся не подходит для этого теста по полу.");
    }

    private async Task<Student> GetStudentAsync(int studentId, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(studentId, ct);
        if (user is { Role: UserRole.Student, Student: not null })
            return user.Student;

        throw new NotFoundException("Учащийся", studentId);
    }
}
