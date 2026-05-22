using System.Linq;
using MediatR;
using Orientir.Application.Interfaces;
using Orientir.Application.Results.DTOs;
using Orientir.Application.Results.Services;

namespace Orientir.Application.Results.Queries;

/// <summary>
/// Запрос карточек для виджета «Нужна поддержка».
/// </summary>
/// <param name="OnlyUnreviewed">Если true (по умолчанию) — только непроверенные. Если false — все завершённые с признаками поддержки.</param>
public record GetSupportNeededResultsQuery(int OwnerId, bool OnlyUnreviewed = true) : IRequest<IReadOnlyList<SupportNeededResultDto>>;

internal sealed class GetSupportNeededResultsQueryHandler(
    ITestSessionRepository sessionRepository,
    IResultDetailsBuilder resultDetailsBuilder)
    : IRequestHandler<GetSupportNeededResultsQuery, IReadOnlyList<SupportNeededResultDto>>
{
    public async Task<IReadOnlyList<SupportNeededResultDto>> Handle(GetSupportNeededResultsQuery request, CancellationToken ct)
    {
        var sessions = await sessionRepository.GetSupportNeededResultsAsync(request.OwnerId, request.OnlyUnreviewed, ct);

        var items = sessions
            .Select(session =>
            {
                var details = resultDetailsBuilder.Build(session);
                var topScale = details.Scales
                    .Where(scale => scale.ShowInResult && scale.Priority is >= 1 and <= 4)
                    .OrderByDescending(scale => scale.Priority)
                    .ThenBy(scale => scale.CheckNumber)
                    .FirstOrDefault();

                if (topScale is not null)
                    return new SupportNeededResultDto(
                        session.Id,
                        session.TestId,
                        session.Test.Name,
                        session.StudentId,
                        session.Student.FullName,
                        details.Student.ClassName,
                        topScale.Priority!.Value,
                        topScale.Color,
                        session.FinishedAt!.Value,
                        details.IsPotentiallyUnreliable);

                // Приоритетные шкалы не попали в интерпретацию, но результат помечен как недостоверный по времени.
                if (details.IsPotentiallyUnreliable)
                    return new SupportNeededResultDto(
                        session.Id,
                        session.TestId,
                        session.Test.Name,
                        session.StudentId,
                        session.Student.FullName,
                        details.Student.ClassName,
                        2,
                        "#FFB74D",
                        session.FinishedAt!.Value,
                        true);

                // Есть «быстрый»/«медленный» ответ по правилам разбора — показываем и здесь, чтобы главная не была пустой при «ужасном» прохождении.
                if (SessionTimingAlertHelper.HasAnyPerAnswerTimingAlert(session))
                    return new SupportNeededResultDto(
                        session.Id,
                        session.TestId,
                        session.Test.Name,
                        session.StudentId,
                        session.Student.FullName,
                        details.Student.ClassName,
                        2,
                        "#FFB74D",
                        session.FinishedAt!.Value,
                        true);

                // Баллы риска уже записаны при завершении теста, но ключи интерпретации не совпали с профилем ученика.
                if (ResultRiskHelper.HasStoredRiskSignal(session))
                    return new SupportNeededResultDto(
                        session.Id,
                        session.TestId,
                        session.Test.Name,
                        session.StudentId,
                        session.Student.FullName,
                        details.Student.ClassName,
                        3,
                        "#E57373",
                        session.FinishedAt!.Value,
                        details.IsPotentiallyUnreliable);

                return null;
            })
            .Where(item => item is not null)
            .Cast<SupportNeededResultDto>()
            .GroupBy(item => item.StudentId)
            .Select(group => group.OrderByDescending(x => x.FinishedAt).First())
            // Хуже (больший Priority у шкалы риска) → лучше; при равном приоритете — сначала более свежие.
            .OrderByDescending(item => item.Priority)
            .ThenByDescending(item => item.FinishedAt)
            .ToArray();

        return items;
    }
}
