using Orientir.Domain.Enums;
using Orientir.Application.Common;

namespace Orientir.Application.Results.DTOs;

/// <summary>
/// Детальный результат одной завершённой сессии тестирования.
/// </summary>
public record ResultDetailsDto(
    int SessionId,
    int TestId,
    string TestName,
    DateTime StartedAt,
    DateTime FinishedAt,
    bool IsChecked,
    bool IsPotentiallyUnreliable,
    string? UnreliabilityWarning,
    ResultStudentDto Student,
    IReadOnlyList<ResultScaleDto> Scales);

/// <summary>
/// Краткие сведения об учащемся в составе результата.
/// </summary>
public record ResultStudentDto(
    int Id,
    string FullName,
    string ClassName,
    int Age,
    Gender Gender);

/// <summary>Одна отображаемая проверка/шкала в детальном результате.</summary>
/// <param name="ScaleDisplayName">Названия шкал из справочника (по параметру ключа), для вкладок UI.</param>
/// <param name="Color">Только цвет из Excel для строки интерпретации; null — на клиенте используется палитра приоритета.</param>
public record ResultScaleDto(
    int CheckNumber,
    string CheckName,
    string ScaleDisplayName,
    bool ShowInResult,
    decimal ActualScore,
    string? Interpretation,
    int? Priority,
    string? Color,
    IReadOnlyList<ResultQuestionDto> Questions,
    IReadOnlyList<ResultScoreBandDto> ScoreBands);

/// <summary>Одна зона баллов по строке ключа (подпись — как в Excel, обычно CheckName).</summary>
public record ResultScoreBandDto(decimal Low, decimal High, string Label);

/// <summary>
/// Один вопрос в составе детального результата по проверке.
/// </summary>
public record ResultQuestionDto(
    int Number,
    string Text,
    string Answer,
    decimal? Score,
    string? Warning);

/// <summary>
/// Тело запроса на установку/снятие флага «Проверено».
/// </summary>
public record SetResultCheckedRequest(bool IsChecked);

/// <summary>
/// Ответ после изменения флага «Проверено».
/// </summary>
public record ResultCheckedDto(int SessionId, bool IsChecked);

/// <summary>
/// Краткая карточка результата для списков и виджетов психолога.
/// </summary>
public record ResultListItemDto(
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

/// <summary>
/// Параметры фильтрации и сортировки списка результатов.
/// </summary>
public record ResultListFilter
{
    public string? ClassFilter { get; init; }
    public Gender? Gender { get; init; }
    public int? TestId { get; init; }
    public int? AgeFrom { get; init; }
    public int? AgeTo { get; init; }
    public bool OnlyUnreviewed { get; init; }
    public ResultSortBy SortBy { get; init; } = ResultSortBy.NewFirst;
}

/// <summary>
/// Варианты сортировки списка результатов.
/// </summary>
public enum ResultSortBy
{
    NewFirst,
    OldFirst,
    ClassAsc,
    ClassDesc,
    AgeAsc,
    AgeDesc
}

/// <summary>
/// Количество непроверенных результатов для виджета психолога.
/// </summary>
public record UnreviewedResultCountDto(int Count);

/// <summary>
/// Карточка результата для виджета «Нужна поддержка».
/// </summary>
public record SupportNeededResultDto(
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

/// <summary>
/// Класс и тест: доля результатов с повышенным риском (приоритет 1–4 и/или сохранённый risk score) выше 50%.
/// </summary>
public record ClassRiskZoneDto(
    string ClassName,
    int TestId,
    string TestName,
    double RiskPercent,
    int TotalSessions,
    int RiskSessions);

/// <summary>
/// Карточка для виджета подозрительного времени прохождения (!).
/// </summary>
public record TimingAnomalyResultDto(
    int SessionId,
    int TestId,
    string TestName,
    int StudentId,
    string StudentFullName,
    string ClassName,
    DateTime FinishedAt,
    string? WarningSummary);
