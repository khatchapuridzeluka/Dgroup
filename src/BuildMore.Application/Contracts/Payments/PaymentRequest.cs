using BuildMore.Domain.Common;

namespace BuildMore.Application.Contracts;

public record PaymentRequest
{
    /// <summary>In dollars; not 0.</summary>
    public required decimal Amount { get; init; }
    public DateOnly? Date { get; init; }
    public PaymentMethod? Method { get; init; }
    public string? Note { get; init; }
}
