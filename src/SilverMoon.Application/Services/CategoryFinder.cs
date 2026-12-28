using SilverMoon.Application.Models;
using SilverMoon.Domain.Expenses;

namespace SilverMoon.Application.Services;

/// <summary>Chooses the category of an expense nobody chose one for: the one its name had last, or a guess from its words.</summary>
internal class CategoryFinder
{
    private readonly IReadOnlyList<ExpenseCategory> _categories;
    private readonly IReadOnlyDictionary<string, Guid> _used;

    public CategoryFinder(IReadOnlyList<ExpenseCategory> categories, IReadOnlyList<ExpenseNameUse> names)
    {
        _categories = categories;
        _used = names.ToDictionary(n => n.Name, n => n.CategoryId);
    }

    public Guid For(string name, string? supplier)
    {
        if (_used.TryGetValue(name.Trim(), out var used))
        {
            return used;
        }

        var category = WithKey(CategoryGuess.For(name, supplier)) ?? WithKey(DefaultCategories.Other) ?? _categories[^1];
        return category.Id;
    }

    private ExpenseCategory? WithKey(string key)
    {
        return _categories.FirstOrDefault(c => c.Key == key);
    }
}
