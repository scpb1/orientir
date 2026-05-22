namespace Orientir.Desktop.Models.Tests;

public sealed record TestListItemResponse(
    int Id,
    string Name,
    string? Description,
    string AccessCode,
    TestMode Mode,
    int QuestionCount);

public sealed record TestDetailsResponse(
    int Id,
    string Name,
    string? Description,
    string AccessCode,
    TestMode Mode,
    int? TimePerQuestion,
    int MinAge,
    int MaxAge,
    TestGender Gender,
    int QuestionCount);

public sealed record TestQuestionResponse(
    int Id,
    int Number,
    string Text,
    QuestionDirection Direction,
    IReadOnlyList<string> ScaleCodes);

public sealed record UpdateTestRequest(
    string Name,
    string? Description);

public enum TestMode
{
    Scales,
    Simple
}

public enum TestGender
{
    Any,
    Male,
    Female
}

public enum QuestionDirection
{
    Positive,
    Negative
}
