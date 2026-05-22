using Orientir.Domain.Entities;
using Orientir.Application.Results.DTOs;

namespace Orientir.Application.Interfaces;

/// <summary>
/// Репозиторий для работы с сессиями прохождения тестов.
/// </summary>
public interface ITestSessionRepository
{
    /// <summary>
    /// Находит тест по коду доступа для сценария прохождения.
    /// </summary>
    Task<Test?> GetTestByAccessCodeAsync(string accessCode, CancellationToken ct = default);

    /// <summary>
    /// Находит тест по идентификатору для сценария прохождения.
    /// </summary>
    Task<Test?> GetTestByIdAsync(int testId, CancellationToken ct = default);

    /// <summary>
    /// Создаёт новую сессию тестирования.
    /// </summary>
    Task<TestSession> CreateAsync(TestSession session, CancellationToken ct = default);

    /// <summary>
    /// Возвращает сессию тестирования текущего учащегося.
    /// </summary>
    Task<TestSession?> GetSessionByIdAsync(int sessionId, int studentId, CancellationToken ct = default);

    /// <summary>
    /// Удаляет незавершённую сессию тестирования.
    /// </summary>
    Task DeleteAsync(TestSession session, CancellationToken ct = default);

    /// <summary>
    /// Возвращает вопрос для конкретной сессии по номеру.
    /// </summary>
    Task<Question?> GetQuestionByNumberAsync(int sessionId, int studentId, int questionNumber, CancellationToken ct = default);

    /// <summary>
    /// Проверяет, принадлежит ли вариант ответа указанному вопросу.
    /// </summary>
    Task<bool> AnswerOptionBelongsToQuestionAsync(int answerOptionId, int questionId, CancellationToken ct = default);

    /// <summary>
    /// Возвращает ранее сохранённый ответ по вопросу в рамках сессии.
    /// </summary>
    Task<SessionAnswer?> GetAnswerAsync(int sessionId, int questionId, CancellationToken ct = default);

    /// <summary>
    /// Сохраняет или обновляет ответ в рамках сессии.
    /// </summary>
    Task SaveAnswerAsync(SessionAnswer answer, CancellationToken ct = default);

    /// <summary>
    /// Загружает сессию со всеми данными, необходимыми для завершения и расчёта.
    /// </summary>
    Task<TestSession?> GetSessionForFinishAsync(int sessionId, int studentId, CancellationToken ct = default);

    /// <summary>
    /// Загружает завершённую сессию для просмотра результата психологом-владельцем теста.
    /// </summary>
    Task<TestSession?> GetResultByIdAsync(int sessionId, int ownerId, CancellationToken ct = default);

    /// <summary>
    /// Возвращает список завершённых результатов текущего психолога с фильтрацией и сортировкой.
    /// </summary>
    Task<(IReadOnlyList<TestSession> Items, int TotalCount)> GetResultsAsync(
        int ownerId,
        ResultListFilter filter,
        CancellationToken ct = default);

    /// <summary>
    /// Возвращает количество непроверенных завершённых результатов текущего психолога.
    /// </summary>
    Task<int> CountUnreviewedResultsAsync(int ownerId, CancellationToken ct = default);

    /// <summary>
    /// Завершённые сессии для виджета «Нужна поддержка» (приоритетные шкалы 1–3 в разборе результата).
    /// </summary>
    /// <param name="onlyUnreviewed">Если true — только с не снятым флагом «Проверено».</param>
    Task<IReadOnlyList<TestSession>> GetSupportNeededResultsAsync(
        int ownerId,
        bool onlyUnreviewed = true,
        CancellationToken ct = default);

    /// <summary>
    /// Все завершённые сессии по тестам психолога (для агрегатов «Зоны риска» и аномалий времени).
    /// </summary>
    Task<IReadOnlyList<TestSession>> GetFinishedSessionsForOwnerAsync(int ownerId, CancellationToken ct = default);

    /// <summary>
    /// Возвращает шкалы по их кодам.
    /// </summary>
    Task<IReadOnlyDictionary<string, Scale>> GetScalesByCodesAsync(
        IEnumerable<string> codes,
        CancellationToken ct = default);

    /// <summary>
    /// Фиксирует завершение сессии и сохраняет рассчитанные баллы по шкалам.
    /// </summary>
    Task FinishAsync(
        TestSession session,
        IReadOnlyCollection<ScaleScore> scaleScores,
        DateTime finishedAt,
        CancellationToken ct = default);

    /// <summary>
    /// Устанавливает или снимает флаг «Проверено» для результата психолога-владельца теста.
    /// </summary>
    Task<bool> SetCheckedAsync(int sessionId, int ownerId, bool isChecked, CancellationToken ct = default);
}
