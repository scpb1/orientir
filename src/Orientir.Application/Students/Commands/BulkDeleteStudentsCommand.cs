using FluentValidation;
using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;

namespace Orientir.Application.Students.Commands;

// ── Request ──────────────────────────────────────────────────────────────────

/// <summary>
/// Команда массового удаления учащихся по списку идентификаторов.
/// Несуществующие Id молча игнорируются — операция идемпотентна.
/// Максимум 100 студентов за один запрос для предотвращения случайного массового удаления.
/// </summary>
/// <param name="Ids">Непустой список идентификаторов учащихся.</param>
public record BulkDeleteStudentsCommand(IReadOnlyList<int> Ids) : IRequest<Unit>;

// ── Handler ──────────────────────────────────────────────────────────────────

internal sealed class BulkDeleteStudentsCommandHandler(IStudentRepository studentRepository)
    : IRequestHandler<BulkDeleteStudentsCommand, Unit>
{
    private const int MaxBulkDeleteCount = 100;

    public async Task<Unit> Handle(BulkDeleteStudentsCommand request, CancellationToken ct)
    {
        if (request.Ids.Count == 0)
            return Unit.Value;

        if (request.Ids.Count > MaxBulkDeleteCount)
            throw new AppException($"Нельзя удалить более {MaxBulkDeleteCount} учащихся за один раз. Передано: {request.Ids.Count}.");

        await studentRepository.DeleteManyAsync(request.Ids, ct);

        return Unit.Value;
    }
}

// ── Validator ────────────────────────────────────────────────────────────────

internal sealed class BulkDeleteStudentsCommandValidator : AbstractValidator<BulkDeleteStudentsCommand>
{
    private const int MaxBulkDeleteCount = 100;

    public BulkDeleteStudentsCommandValidator()
    {
        RuleFor(x => x.Ids)
            .NotEmpty()
            .WithMessage("Список идентификаторов не должен быть пустым.");

        RuleFor(x => x.Ids.Count)
            .LessThanOrEqualTo(MaxBulkDeleteCount)
            .WithMessage($"Нельзя удалить более {MaxBulkDeleteCount} учащихся за один раз.");
    }
}
