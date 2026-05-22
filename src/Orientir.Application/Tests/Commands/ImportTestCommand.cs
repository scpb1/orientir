using MediatR;
using Orientir.Application.Common.Exceptions;
using Orientir.Application.Interfaces;
using Orientir.Application.Tests.DTOs;

namespace Orientir.Application.Tests.Commands;

public record ImportTestCommand(Stream FileStream, int OwnerId) : IRequest<TestDetailsDto>;

internal sealed class ImportTestCommandHandler(
    ITestImportService testImportService,
    ITestRepository testRepository,
    ITestAccessCodeGenerator accessCodeGenerator)
    : IRequestHandler<ImportTestCommand, TestDetailsDto>
{
    public async Task<TestDetailsDto> Handle(ImportTestCommand request, CancellationToken ct)
    {
        var test = testImportService.ParseExcel(request.FileStream);

        var normalizedName = test.Name.Trim();
        if (await testRepository.NameExistsAsync(normalizedName, excludingTestId: null, ct))
            throw new AppException($"Тест с названием «{normalizedName}» уже существует.");

        test.Name = normalizedName;
        test.OwnerId = request.OwnerId;
        test.AccessCode = await accessCodeGenerator.GenerateUniqueAsync(ct);

        await testRepository.CreateAsync(test, ct);
        return test.ToDetailsDto();
    }
}
