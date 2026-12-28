using SilverMoon.Application.Contracts;

namespace SilverMoon.Application.Interfaces.Services;

public interface IImportService
{
    /// <summary>Reads the workbook and shows what would be imported, without saving anything.</summary>
    ImportPreviewResponse Preview(Stream file);

    /// <summary>Imports the workbook as a new project; existing projects are never changed.</summary>
    Task<ProjectResponse> ImportAsync(Stream file, string fileName, ImportRequest request, CancellationToken cancellationToken = default);
}
