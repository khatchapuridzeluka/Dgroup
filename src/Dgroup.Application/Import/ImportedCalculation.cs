using Dgroup.Domain.Calculations;
using Dgroup.Domain.Common;

namespace Dgroup.Application.Import;

public record ImportedCalculation
{
    public required string Name { get; init; }
    public required Currency Currency { get; init; }
    public required IReadOnlyList<CalculationLine> Lines { get; init; }
}
