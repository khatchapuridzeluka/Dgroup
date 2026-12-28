namespace SilverMoon.Domain.Calculations;

/// <summary>One line of a calculation. A negative amount is subtracted. Stored as JSON inside the calculation.</summary>
public record CalculationLine
{
    public required string Name { get; init; }
    public required decimal Amount { get; init; }
}
