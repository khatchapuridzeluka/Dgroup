using Dgroup.Application.Models;

namespace Dgroup.Application.Interfaces;

public interface IWorkbookReader
{
    /// <summary>Reads an .xlsx file; throws an InvalidRequestException when it is not one.</summary>
    Workbook Read(Stream file);
}
