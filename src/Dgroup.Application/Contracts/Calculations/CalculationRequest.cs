using Dgroup.Domain.Calculations;
using Dgroup.Domain.Common;

namespace Dgroup.Application.Contracts;

public record CalculationRequest
{
    public required string Name { get; init; }
    public required Currency Currency { get; init; }
    public string? Note { get; init; }

    /// <summary>All lines in order; a save replaces the earlier ones.</summary>
    public required IReadOnlyList<CalculationLine> Lines { get; init; }
}
