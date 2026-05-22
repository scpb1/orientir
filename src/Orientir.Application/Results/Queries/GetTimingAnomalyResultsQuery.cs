using System.Linq;
using MediatR;
using Orientir.Application.Interfaces;
using Orientir.Application.Results.DTOs;
using Orientir.Application.Results.Services;

namespace Orientir.Application.Results.Queries;

/// <summary>
/// Завершённые непроверенные результаты с подозрительным временем ответов (флаг недостоверности).
/// </summary>
public record GetTimingAnomalyResultsQuery(int OwnerId) : IRequest<IReadOnlyList<TimingAnomalyResultDto>>;

internal sealed class GetTimingAnomalyResultsQueryHandler(
    ITestSessionRepository sessionRepository,
    IResultDetailsBuilder resultDetailsBuilder)
    : IRequestHandler<GetTimingAnomalyResultsQuery, IReadOnlyList<TimingAnomalyResultDto>>
{
    public async Task<IReadOnlyList<TimingAnomalyResultDto>> Handle(GetTimingAnomalyResultsQuery request, CancellationToken ct)
    {
        var sessions = await sessionRepository.GetFinishedSessionsForOwnerAsync(request.OwnerId, ct);

        var items = sessions
            .Where(session => !session.IsChecked)
            .Select(session =>
            {
                var details = resultDetailsBuilder.Build(session);
                var questionTimingWarning = FirstQuestionTimingWarning(details);
                var anyAnswerTimingAlert = SessionTimingAlertHelper.HasAnyPerAnswerTimingAlert(session);
                if (!details.IsPotentiallyUnreliable &&
                    string.IsNullOrEmpty(questionTimingWarning) &&
                    !anyAnswerTimingAlert)
                    return null;

                var warning = !string.IsNullOrEmpty(details.UnreliabilityWarning)
                    ? details.UnreliabilityWarning
                    : !string.IsNullOrEmpty(questionTimingWarning)
                        ? questionTimingWarning
                        : "Есть ответы с подозрительной скоростью (см. разбор результата).";

                return new TimingAnomalyResultDto(
                    session.Id,
                    session.TestId,
                    session.Test.Name,
                    session.StudentId,
                    session.Student.FullName,
                    details.Student.ClassName,
                    session.FinishedAt!.Value,
                    warning);
            })
            .Where(x => x is not null)
            .Cast<TimingAnomalyResultDto>()
            .OrderByDescending(x => x.FinishedAt)
            .ToArray();

        return items;
    }

    /// <summary>
    /// Предупреждения по быстроте/длительности ответа на вопрос (как в деталях «!»), даже если
    /// агрегат ВРЕМЯ_Б/ВРЕМЯ_Д ещё не дал флаг недостоверности.
    /// </summary>
    private static string? FirstQuestionTimingWarning(ResultDetailsDto details) =>
        details.Scales
            .SelectMany(s => s.Questions)
            .Select(q => q.Warning)
            .FirstOrDefault(w => !string.IsNullOrWhiteSpace(w));
}
