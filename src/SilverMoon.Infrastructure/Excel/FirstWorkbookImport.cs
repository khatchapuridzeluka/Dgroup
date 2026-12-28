using SilverMoon.Application.Contracts;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace SilverMoon.Infrastructure.Excel;

public static class FirstWorkbookImport
{
    /// <summary>
    /// Imports the workbook in the folder when the database has no project yet, so the first start already shows the real
    /// numbers. A workbook that cannot be read is only logged: it can still be imported by hand.
    /// </summary>
    public static async Task ImportFirstWorkbookAsync(
        this IServiceProvider services, string folder, CancellationToken cancellationToken = default)
    {
        var file = Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "*.xlsx")
                .Where(f => !Path.GetFileName(f).StartsWith('~'))
                .Order(StringComparer.Ordinal)
                .FirstOrDefault()
            : null;
        if (file is null)
        {
            return;
        }

        await using var scope = services.CreateAsyncScope();
        if ((await scope.ServiceProvider.GetRequiredService<IProjectStore>().GetAllAsync(cancellationToken)).Count > 0)
        {
            return;
        }

        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(FirstWorkbookImport));
        try
        {
            var import = scope.ServiceProvider.GetRequiredService<IImportService>();
            await using var stream = File.OpenRead(file);
            var preview = import.Preview(stream);
            stream.Position = 0;
            var name = string.IsNullOrWhiteSpace(preview.Name) ? Path.GetFileNameWithoutExtension(file) : preview.Name;
            var project = await import.ImportAsync(
                stream, Path.GetFileName(file), new ImportRequest { Name = name, UsdRate = preview.UsdRate }, cancellationToken);
            logger.LogInformation("Imported {Expenses} expenses, {Deals} deals and {Payments} payments from {File} as {Project}",
                preview.Counts.Expenses, preview.Counts.Deals, preview.Counts.Payments, Path.GetFileName(file), project.Name);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "{File} could not be imported; it can be imported from the Excel page", Path.GetFileName(file));
        }
    }
}
