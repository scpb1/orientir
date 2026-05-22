using Orientir.Domain.Entities;

namespace Orientir.Application.Interfaces;

public interface ITestImportService
{
    Test ParseExcel(Stream fileStream);
}
