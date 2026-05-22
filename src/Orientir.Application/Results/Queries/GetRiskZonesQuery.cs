using MediatR;
using Orientir.Application.Interfaces;
using Orientir.Application.Results.DTOs;
using Orientir.Application.Results.Services;

namespace Orientir.Application.Results.Queries;

/// <summary>
/// Агрегат по классам и тестам: если более 50% завершённых результатов считаются повышенным риском
/// (см. <see cref="ResultRiskHelper.CountsAsElevatedRisk"/>) и в классе есть хотя бы один непроверенный результат.
/// </summary>
public record GetRiskZonesQuery(int OwnerId) : IRequest<IReadOnlyList<ClassRiskZoneDto>>;

internal sealed class GetRiskZonesQueryHandler(
    ITestSessionRepository sessionRepository,
    IResultDetailsBuilder resultDetailsBuilder)
    : IRequestHandler<GetRiskZonesQuery, IReadOnlyList<ClassRiskZoneDto>>
{
    public async Task<IReadOnlyList<ClassRiskZoneDto>> Handle(GetRiskZonesQuery request, CancellationToken ct)
    {
        var sessions = await sessionRepository.GetFinishedSessionsForOwnerAsync(request.OwnerId, ct);

        var aggregates = new Dictionary<(string ClassName, int TestId), (string TestName, int Total, int Risk, int Unreviewed)>();

        foreach (var session in sessions)
        {
            var details = resultDetailsBuilder.Build(session);
            var key = (details.Student.ClassName, session.TestId);

            aggregates.TryGetValue(key, out var bucket);

            var riskIncrement = ResultRiskHelper.CountsAsElevatedRisk(details, session) ? 1 : 0;
            var unreviewedIncrement = session.IsChecked ? 0 : 1;
            aggregates[key] = (
                session.Test.Name,
                bucket.Total + 1,
                bucket.Risk + riskIncrement,
                bucket.Unreviewed + unreviewedIncrement);
        }

        var result = new List<ClassRiskZoneDto>();

        foreach (var entry in aggregates)
        {
            var (className, testId) = entry.Key;
            var (testName, total, risk, unreviewed) = entry.Value;

            if (total <= 0)
                continue;

            var percent = risk * 100.0 / total;
            if (percent > 50 && unreviewed > 0)
            {
                result.Add(new ClassRiskZoneDto(
                    className,
                    testId,
                    testName,
                    Math.Round(percent, 1),
                    total,
                    risk));
            }
        }

        return result
            .OrderByDescending(z => z.RiskPercent)
            .ThenBy(z => z.ClassName, StringComparer.Ordinal)
            .ThenBy(z => z.TestName, StringComparer.Ordinal)
            .ToArray();
    }
}
