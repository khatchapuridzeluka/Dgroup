using SilverMoon.Domain.Common;

namespace SilverMoon.Application.Contracts;

public record PaymentResponse
{
    public required Guid Id { get; init; }
    public required Guid DealId { get; init; }
    public required decimal Amount { get; init; }

    /// <summary>Null when the workbook had no date for it.</summary>
    public DateOnly? Date { get; init; }
    public PaymentMethod? Method { get; init; }
    public string? Note { get; init; }
    public string? Source { get; init; }
}
