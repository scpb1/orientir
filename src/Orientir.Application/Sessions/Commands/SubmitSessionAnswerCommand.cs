using FluentValidation;
using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Domain.Entities;

namespace Orientir.Application.Sessions.Commands;

/// <summary>
/// Команда сохранения ответа учащегося на вопрос.
/// </summary>
public record SubmitSessionAnswerCommand(
    int SessionId,
    int StudentId,
    int QuestionNumber,
    int AnswerOptionId,
    decimal AnsweredInSec) : IRequest<Unit>;

internal sealed class SubmitSessionAnswerCommandHandler(ITestSessionRepository sessionRepository)
    : IRequestHandler<SubmitSessionAnswerCommand, Unit>
{
    public async Task<Unit> Handle(SubmitSessionAnswerCommand request, CancellationToken ct)
    {
        var session = await sessionRepository.GetSessionByIdAsync(request.SessionId, request.StudentId, ct)
            ?? throw new NotFoundException("Сессия", request.SessionId);

        if (session.FinishedAt.HasValue)
            throw new AppException("Сессия уже завершена.");

        var question = await sessionRepository.GetQuestionByNumberAsync(request.SessionId, request.StudentId, request.QuestionNumber, ct)
            ?? throw new NotFoundException("Вопрос", request.QuestionNumber);

        var answerBelongsToQuestion = await sessionRepository.AnswerOptionBelongsToQuestionAsync(request.AnswerOptionId, question.Id, ct);
        if (!answerBelongsToQuestion)
            throw new AppException("Выбранный вариант ответа не относится к указанному вопросу.");

        var existingAnswer = await sessionRepository.GetAnswerAsync(session.Id, question.Id, ct);
        if (existingAnswer is null)
        {
            existingAnswer = new SessionAnswer
            {
                SessionId = session.Id,
                QuestionId = question.Id
            };
        }

        existingAnswer.AnswerOptionId = request.AnswerOptionId;
        existingAnswer.AnsweredInSec = request.AnsweredInSec;

        try
        {
            await sessionRepository.SaveAnswerAsync(existingAnswer, ct);
        }
        catch (Exception ex) when (ex.Message.Contains("duplicate") || ex.Message.Contains("unique"))
        {
            // Race condition: между проверкой и созданием другой запрос создал ответ
            // Повторяем попытку с обновлением существующего ответа
            existingAnswer = await sessionRepository.GetAnswerAsync(session.Id, question.Id, ct);
            if (existingAnswer is not null)
            {
                existingAnswer.AnswerOptionId = request.AnswerOptionId;
                existingAnswer.AnsweredInSec = request.AnsweredInSec;
                await sessionRepository.SaveAnswerAsync(existingAnswer, ct);
            }
            else
            {
                throw;
            }
        }

        return Unit.Value;
    }
}

internal sealed class SubmitSessionAnswerCommandValidator : AbstractValidator<SubmitSessionAnswerCommand>
{
    public SubmitSessionAnswerCommandValidator()
    {
        RuleFor(x => x.SessionId).GreaterThan(0);
        RuleFor(x => x.StudentId).GreaterThan(0);
        RuleFor(x => x.QuestionNumber).GreaterThan(0);
        RuleFor(x => x.AnswerOptionId).GreaterThan(0);

        RuleFor(x => x.AnsweredInSec)
            .GreaterThan(0)
            .WithMessage("Время ответа должно быть положительным числом.")
            .LessThanOrEqualTo(3600)
            .WithMessage("Время ответа не может превышать 3600 секунд (1 час).");
    }
}
