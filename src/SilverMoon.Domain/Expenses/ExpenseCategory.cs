using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;

namespace SilverMoon.Domain.Expenses;

public class ExpenseCategory : TrackedRecord
{
    public const int MaxNameLength = 60;
    public const int MaxColorLength = 20;
    public const int MaxKeyLength = 20;

    private ExpenseCategory()
    {
    }

    public ExpenseCategory(Guid id, Guid projectId, int position, string name, string color, CategoryKind kind, string? key = null)
        : base(id, projectId)
    {
        Position = position;
        Key = key;
        Edit(name, color, kind);
    }

    public string Name { get; private set; } = null!;

    /// <summary>The name of a colour in the interface's palette, for example "blue".</summary>
    public string Color { get; private set; } = null!;

    public CategoryKind Kind { get; private set; }

    public int Position { get; private set; }

    /// <summary>Which of the usual categories it started as, so a guess still finds it after it is renamed; null for one added by hand.</summary>
    public string? Key { get; private set; }

    public override RecordType RecordType => RecordType.ExpenseCategory;

    public override string Title => Name;

    public void Edit(string name, string color, CategoryKind kind)
    {
        Name = name.Trim();
        Color = color.Trim();
        Kind = kind;
    }
}
