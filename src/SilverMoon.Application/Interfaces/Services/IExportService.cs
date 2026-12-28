using SilverMoon.Application.Contracts;
using SilverMoon.Application.Models;

namespace SilverMoon.Application.Interfaces.Services;

public interface IExportService
{
    /// <summary>Everything in the project as a workbook.</summary>
    Task<ExportedFile> ExportProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    /// <summary>The expenses that match the filters as a workbook.</summary>
    Task<ExportedFile> ExportExpensesAsync(Guid projectId, ExpenseQuery query, CancellationToken cancellationToken = default);
}
