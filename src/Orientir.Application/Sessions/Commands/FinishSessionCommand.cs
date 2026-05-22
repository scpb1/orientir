using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Sessions.DTOs;
using Orientir.Application.Sessions.Services;
using Orientir.Domain.Entities;

namespace Orientir.Application.Sessions.Commands;

/// <summary>
/// Команда завершения сессии с базовым расчётом шкал.
/// </summary>
public record FinishSessionCommand(int SessionId, int StudentId) : IRequest<FinishSessionResponseDto>;

internal sealed class FinishSessionCommandHandler(
    ITestSessionRepository sessionRepository,
    ISessionScoreCalculator scoreCalculator,
    ISessionResultCompiler resultCompiler)
    : IRequestHandler<FinishSessionCommand, FinishSessionResponseDto>
{
    public async Task<FinishSessionResponseDto> Handle(FinishSessionCommand request, CancellationToken ct)
    {
        var session = await sessionRepository.GetSessionForFinishAsync(request.SessionId, request.StudentId, ct)
            ?? throw new NotFoundException("Сессия", request.SessionId);

        if (session.FinishedAt.HasValue)
            throw new AppException("Сессия уже завершена.");

        var scales = await sessionRepository.GetScalesByCodesAsync(
            [Scale.CodeTimeB, Scale.CodeTimeD, Scale.CodeRisk],
            ct);

        var calculation = scoreCalculator.CalculateBasic(session, scales);
        var finalScores = resultCompiler.Compile(session, calculation, scales);
        var finishedAt = DateTime.UtcNow;
        await sessionRepository.FinishAsync(session, finalScores, finishedAt, ct);

        return new FinishSessionResponseDto(session.Id, finishedAt, finalScores.Count);
    }
}
