using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Tests.DTOs;

namespace Orientir.Application.Tests.Commands;

/// <summary>
/// Команда изменения названия и описания теста.
/// </summary>
public record UpdateTestCommand(
    int Id,
    int OwnerId,
    string Name,
    string? Description) : IRequest<TestDetailsDto>;

internal sealed class UpdateTestCommandHandler(ITestRepository testRepository)
    : IRequestHandler<UpdateTestCommand, TestDetailsDto>
{
    public async Task<TestDetailsDto> Handle(UpdateTestCommand request, CancellationToken ct)
    {
        var test = await testRepository.GetByIdAsync(request.Id, request.OwnerId, ct)
            ?? throw new NotFoundException("Тест", request.Id);

        var normalizedName = request.Name.Trim();
        if (await testRepository.NameExistsAsync(normalizedName, test.Id, ct))
            throw new AppException($"Тест с названием «{normalizedName}» уже существует.");

        test.Name = normalizedName;
        test.Description = string.IsNullOrWhiteSpace(request.Description)
            ? null
            : request.Description.Trim();

        await testRepository.UpdateAsync(test, ct);
        return test.ToDetailsDto();
    }
}
