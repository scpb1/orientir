using FluentValidation;
using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Students.DTOs;
using Orientir.Domain.Enums;

namespace Orientir.Application.Students.Commands;

/// <summary>
/// Обновление заметки и/или признака избранного у учащегося для текущего психолога.
/// </summary>
public record UpsertPsychologistStudentBookmarkCommand(
    int PsychologistUserId,
    int StudentUserId,
    bool? IsFavorite,
    string? Note) : IRequest<Unit>;

internal sealed class UpsertPsychologistStudentBookmarkCommandHandler(
    IStudentRepository studentRepository,
    IPsychologistStudentBookmarkRepository bookmarks)
    : IRequestHandler<UpsertPsychologistStudentBookmarkCommand, Unit>
{
    public async Task<Unit> Handle(UpsertPsychologistStudentBookmarkCommand request, CancellationToken ct)
    {
        var user = await studentRepository.GetByIdAsync(request.StudentUserId, ct)
            ?? throw new NotFoundException("Учащийся", request.StudentUserId);

        if (user.Role != UserRole.Student)
            throw new NotFoundException("Учащийся", request.StudentUserId);

        await bookmarks.UpsertAsync(
            request.PsychologistUserId,
            request.StudentUserId,
            request.IsFavorite,
            request.Note,
            ct);

        return Unit.Value;
    }
}

internal sealed class UpsertPsychologistStudentBookmarkValidator : AbstractValidator<UpsertPsychologistStudentBookmarkCommand>
{
    public UpsertPsychologistStudentBookmarkValidator()
    {
        RuleFor(x => x.PsychologistUserId).GreaterThan(0);
        RuleFor(x => x.StudentUserId).GreaterThan(0);
        RuleFor(x => x.Note!)
            .MaximumLength(2000)
            .When(x => x.Note is not null);
        RuleFor(x => x)
            .Must(x => x.IsFavorite.HasValue || x.Note is not null)
            .WithMessage("Укажите избранное или текст заметки.");
    }
}
