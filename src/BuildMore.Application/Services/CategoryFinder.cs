using BuildMore.Application.Models;

namespace BuildMore.Application.Services;

/// <summary>Finds the category of an expense nobody chose one for: the one its name had last.</summary>
internal class CategoryFinder
{
    private readonly IReadOnlyDictionary<string, Guid> _used;

    public CategoryFinder(IReadOnlyList<ExpenseNameUse> names)
    {
        _used = names.ToDictionary(n => n.Name, n => n.CategoryId);
    }

    public Guid? For(string name)
    {
        return _used.TryGetValue(name.Trim(), out var used) ? used : null;
    }
}
