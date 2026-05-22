using Orientir.Domain.Enums;

namespace Orientir.Application.Tests.DTOs;

/// <summary>
/// Краткая карточка теста для списка психолога.
/// </summary>
public record TestListItemDto(
    int Id,
    string Name,
    string? Description,
    string AccessCode,
    TestMode Mode,
    int QuestionCount);

/// <summary>
/// Детали теста.
/// </summary>
public record TestDetailsDto(
    int Id,
    string Name,
    string? Description,
    string AccessCode,
    TestMode Mode,
    int? TimePerQuestion,
    int MinAge,
    int MaxAge,
    Gender Gender,
    int QuestionCount);

/// <summary>
/// Вопрос теста для экрана деталей.
/// </summary>
public record TestQuestionDto(
    int Id,
    int Number,
    string Text,
    QuestionDirection Direction,
    IReadOnlyList<string> ScaleCodes);
