using Dgroup.Domain.Calculations;
using Dgroup.Domain.Common;

namespace Dgroup.Application.Contracts;

public record CalculationResponse
{
    public required Guid Id { get; init; }
    public required string Name { get; init; }
    public required Currency Currency { get; init; }
    public string? Note { get; init; }
    public required IReadOnlyList<CalculationLine> Lines { get; init; }
    public required decimal Total { get; init; }
    public required DateTimeOffset UpdatedAt { get; init; }
}
