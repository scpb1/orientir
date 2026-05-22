using Orientir.Domain.Entities;

namespace Orientir.Application.Tests.DTOs;

/// <summary>
/// Маппинг доменных сущностей тестов в DTO.
/// </summary>
public static class TestMappings
{
    public static TestListItemDto ToListItemDto(this Test test) =>
        new(
            test.Id,
            test.Name,
            test.Description,
            test.AccessCode,
            test.Mode,
            test.Questions.Count);

    public static TestDetailsDto ToDetailsDto(this Test test) =>
        new(
            test.Id,
            test.Name,
            test.Description,
            test.AccessCode,
            test.Mode,
            test.TimePerQuestion,
            test.MinAge,
            test.MaxAge,
            test.Gender,
            test.Questions.Count);

    public static TestQuestionDto ToQuestionDto(this Question question) =>
        new(
            question.Id,
            question.Number,
            question.Text,
            question.Direction,
            question.QuestionScales
                .Select(link => link.Scale.Code)
                .OrderBy(code => code)
                .ToArray());
}
