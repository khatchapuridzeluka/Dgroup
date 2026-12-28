namespace SilverMoon.Domain.Activity;

/// <summary>One changed field of a record: its name and the value before and after. Stored as JSON.</summary>
public record FieldChange
{
    public required string Field { get; init; }
    public string? Old { get; init; }
    public string? New { get; init; }
}
