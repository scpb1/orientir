namespace Orientir.Desktop.Models.Sessions;

public sealed record SessionLookupResponse(
    bool Eligible,
    string? Reason,
    int? TestId,
    string? TestName,
    string? Description,
    int? QuestionCount);

public sealed record StartSessionRequest(int TestId);

public sealed record StartSessionResponse(int SessionId);

public sealed record SessionQuestionResponse(
    int SessionId,
    int TestId,
    string TestName,
    int QuestionNumber,
    int QuestionCount,
    string Text,
    int? TimeLimitSec,
    IReadOnlyList<SessionQuestionOptionResponse> Options,
    int? SelectedAnswerOptionId,
    decimal? SelectedAnsweredInSec);

public sealed record SessionQuestionOptionResponse(int Id, string Text);

public sealed record SubmitSessionAnswerRequest(
    int QuestionNumber,
    int AnswerOptionId,
    decimal AnsweredInSec);

public sealed record FinishSessionResponse(
    int SessionId,
    DateTime FinishedAt,
    int ScaleScoreCount);

public sealed record TestFinishedState(
    int SessionId,
    string TestName,
    DateTime FinishedAt,
    int ScaleScoreCount);
