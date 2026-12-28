using SilverMoon.Domain.Calculations;
using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Import;

public record ImportedCalculation
{
    public required string Name { get; init; }
    public required Currency Currency { get; init; }
    public required IReadOnlyList<CalculationLine> Lines { get; init; }
}
