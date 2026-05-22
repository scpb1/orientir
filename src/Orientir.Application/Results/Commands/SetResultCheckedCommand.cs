using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Results.DTOs;

namespace Orientir.Application.Results.Commands;

/// <summary>
/// Команда установки или снятия флага «Проверено» у результата тестирования.
/// </summary>
public record SetResultCheckedCommand(int SessionId, int OwnerId, bool IsChecked) : IRequest<ResultCheckedDto>;

internal sealed class SetResultCheckedCommandHandler(ITestSessionRepository sessionRepository)
    : IRequestHandler<SetResultCheckedCommand, ResultCheckedDto>
{
    public async Task<ResultCheckedDto> Handle(SetResultCheckedCommand request, CancellationToken ct)
    {
        var updated = await sessionRepository.SetCheckedAsync(request.SessionId, request.OwnerId, request.IsChecked, ct);

        if (!updated)
            throw new NotFoundException("Результат", request.SessionId);

        return new ResultCheckedDto(request.SessionId, request.IsChecked);
    }
}
