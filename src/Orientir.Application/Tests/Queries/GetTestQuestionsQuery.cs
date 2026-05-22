using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Tests.DTOs;

namespace Orientir.Application.Tests.Queries;

/// <summary>
/// Запрос вопросов теста психолога.
/// </summary>
public record GetTestQuestionsQuery(int TestId, int OwnerId) : IRequest<IReadOnlyList<TestQuestionDto>>;

internal sealed class GetTestQuestionsQueryHandler(ITestRepository testRepository)
    : IRequestHandler<GetTestQuestionsQuery, IReadOnlyList<TestQuestionDto>>
{
    public async Task<IReadOnlyList<TestQuestionDto>> Handle(GetTestQuestionsQuery request, CancellationToken ct)
    {
        var test = await testRepository.GetByIdAsync(request.TestId, request.OwnerId, ct)
            ?? throw new NotFoundException("Тест", request.TestId);

        var questions = await testRepository.GetQuestionsAsync(test.Id, request.OwnerId, ct);
        return questions.Select(question => question.ToQuestionDto()).ToArray();
    }
}
