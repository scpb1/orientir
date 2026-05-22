using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Sessions.DTOs;

namespace Orientir.Application.Sessions.Queries;

/// <summary>
/// Получение конкретного вопроса для текущей сессии учащегося.
/// </summary>
public record GetSessionQuestionQuery(int SessionId, int StudentId, int QuestionNumber) : IRequest<SessionQuestionDto>;

internal sealed class GetSessionQuestionQueryHandler(ITestSessionRepository sessionRepository)
    : IRequestHandler<GetSessionQuestionQuery, SessionQuestionDto>
{
    public async Task<SessionQuestionDto> Handle(GetSessionQuestionQuery request, CancellationToken ct)
    {
        var session = await sessionRepository.GetSessionByIdAsync(request.SessionId, request.StudentId, ct)
            ?? throw new NotFoundException("Сессия", request.SessionId);

        if (session.FinishedAt.HasValue)
            throw new AppException("Сессия уже завершена.");

        var question = await sessionRepository.GetQuestionByNumberAsync(request.SessionId, request.StudentId, request.QuestionNumber, ct)
            ?? throw new NotFoundException("Вопрос", request.QuestionNumber);

        var existingAnswer = await sessionRepository.GetAnswerAsync(session.Id, question.Id, ct);

        // В БД вариант ответа хранится как одна строка AnswerOption на шкалу.
        // Для ученика группируем их по тексту и используем первый Id как представителя варианта.
        var groupedOptions = question.AnswerOptions
            .GroupBy(option => option.Text, StringComparer.Ordinal)
            .Select(group => group.OrderBy(option => option.Id).First())
            .OrderBy(option => option.Id)
            .Select(option => new SessionQuestionOptionDto(option.Id, option.Text))
            .ToList();

        int? selectedAnswerOptionId = null;
        if (existingAnswer is not null)
        {
            var selectedText = question.AnswerOptions
                .FirstOrDefault(option => option.Id == existingAnswer.AnswerOptionId)
                ?.Text;

            selectedAnswerOptionId = groupedOptions
                .FirstOrDefault(option => option.Text == selectedText)
                ?.Id;
        }

        return new SessionQuestionDto(
            session.Id,
            session.TestId,
            session.Test.Name,
            question.Number,
            session.Test.Questions.Count,
            question.Text,
            session.Test.EffectiveTimeLimit,
            groupedOptions,
            selectedAnswerOptionId,
            existingAnswer?.AnsweredInSec);
    }
}
