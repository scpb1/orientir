using Orientir.Desktop.Models.Students;

namespace Orientir.Desktop.Models.Results;

public sealed record ResultListItemResponse(
    int SessionId,
    int TestId,
    string TestName,
    int StudentId,
    string StudentFullName,
    string ClassName,
    int Age,
    Gender Gender,
    DateTime FinishedAt,
    bool IsChecked);

public sealed record ResultDetailsResponse(
    int SessionId,
    int TestId,
    string TestName,
    DateTime StartedAt,
    DateTime FinishedAt,
    bool IsChecked,
    bool IsPotentiallyUnreliable,
    string? UnreliabilityWarning,
    ResultStudentResponse Student,
    IReadOnlyList<ResultScaleResponse> Scales);

public sealed record ResultStudentResponse(
    int Id,
    string FullName,
    string ClassName,
    int Age,
    Gender Gender);

public sealed record ResultScaleResponse(
    int CheckNumber,
    string CheckName,
    string ScaleDisplayName,
    bool ShowInResult,
    decimal ActualScore,
    string? Interpretation,
    int? Priority,
    string? Color,
    IReadOnlyList<ResultQuestionResponse> Questions,
    IReadOnlyList<ResultScoreBandResponse> ScoreBands);

public sealed record ResultScoreBandResponse(decimal Low, decimal High, string Label);

public sealed record ResultQuestionResponse(
    int Number,
    string Text,
    string Answer,
    decimal? Score,
    string? Warning);

public sealed record SetResultCheckedRequest(bool IsChecked);

public sealed record ResultCheckedResponse(int SessionId, bool IsChecked);

public enum ResultSortBy
{
    NewFirst,
    OldFirst,
    ClassAsc,
    ClassDesc,
    AgeAsc,
    AgeDesc
}
