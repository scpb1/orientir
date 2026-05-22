namespace Orientir.Desktop.Models.Students;

public sealed record ImportStudentResultResponse(
    int RowNumber,
    string? FullName,
    string? Login,
    string? Password,
    string? Error,
    bool IsSuccess);
