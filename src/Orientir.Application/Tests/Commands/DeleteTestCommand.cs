using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;

namespace Orientir.Application.Tests.Commands;

/// <summary>
/// Команда удаления теста психолога.
/// </summary>
public record DeleteTestCommand(int Id, int OwnerId) : IRequest<Unit>;

internal sealed class DeleteTestCommandHandler(ITestRepository testRepository)
    : IRequestHandler<DeleteTestCommand, Unit>
{
    public async Task<Unit> Handle(DeleteTestCommand request, CancellationToken ct)
    {
        var test = await testRepository.GetByIdAsync(request.Id, request.OwnerId, ct)
            ?? throw new NotFoundException("Тест", request.Id);

        await testRepository.DeleteAsync(test, ct);
        return Unit.Value;
    }
}
