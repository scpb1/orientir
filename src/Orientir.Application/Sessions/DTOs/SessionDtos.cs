namespace Orientir.Application.Sessions.DTOs;

/// <summary>
/// Ответ на поиск теста по коду доступа.
/// </summary>
public record SessionLookupResultDto(
    bool Eligible,
    string? Reason,
    int? TestId,
    string? TestName,
    string? Description,
    int? QuestionCount);

/// <summary>
/// Ответ на старт сессии тестирования.
/// </summary>
public record StartSessionResponseDto(int SessionId);

/// <summary>
/// Тело запроса на старт сессии.
/// </summary>
public record StartSessionRequest(int TestId);

/// <summary>
/// Вариант ответа для экрана прохождения теста.
/// </summary>
public record SessionQuestionOptionDto(int Id, string Text);

/// <summary>
/// Вопрос теста для учащегося.
/// </summary>
public record SessionQuestionDto(
    int SessionId,
    int TestId,
    string TestName,
    int QuestionNumber,
    int QuestionCount,
    string Text,
    int? TimeLimitSec,
    IReadOnlyList<SessionQuestionOptionDto> Options,
    int? SelectedAnswerOptionId,
    decimal? SelectedAnsweredInSec);

/// <summary>
/// Тело запроса на сохранение ответа в сессии.
/// </summary>
public record SubmitSessionAnswerRequest(
    int QuestionNumber,
    int AnswerOptionId,
    decimal AnsweredInSec);

/// <summary>
/// Ответ на завершение сессии тестирования.
/// </summary>
public record FinishSessionResponseDto(
    int SessionId,
    DateTime FinishedAt,
    int ScaleScoreCount);
