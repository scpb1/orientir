namespace Orientir.Desktop.Models.Results;

public sealed record UnreviewedResultCountResponse(int Count);

public sealed record ClassRiskZoneResponse(
    string ClassName,
    int TestId,
    string TestName,
    double RiskPercent,
    int TotalSessions,
    int RiskSessions);

public sealed record TimingAnomalyResultResponse(
    int SessionId,
    int TestId,
    string TestName,
    int StudentId,
    string StudentFullName,
    string ClassName,
    DateTime FinishedAt,
    string? WarningSummary);

public sealed record SupportNeededResultResponse(
    int SessionId,
    int TestId,
    string TestName,
    int StudentId,
    string StudentFullName,
    string ClassName,
    int Priority,
    string? Color,
    DateTime FinishedAt,
    bool IsPotentiallyUnreliable);
