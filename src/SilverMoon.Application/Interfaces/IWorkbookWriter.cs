using SilverMoon.Application.Models;

namespace SilverMoon.Application.Interfaces;

public interface IWorkbookWriter
{
    /// <summary>Makes an .xlsx file with one sheet per list: a title row that stays in view, filters, and totals as formulas.</summary>
    byte[] Write(IReadOnlyList<ExportSheet> sheets);
}
