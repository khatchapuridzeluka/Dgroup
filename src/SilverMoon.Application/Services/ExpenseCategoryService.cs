using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Interfaces;
using SilverMoon.Application.Interfaces.Services;
using SilverMoon.Domain.Expenses;

namespace SilverMoon.Application.Services;

public class ExpenseCategoryService : IExpenseCategoryService
{
    private readonly IExpenseCategoryStore _categories;
    private readonly IExpenseStore _expenses;
    private readonly IProjectStore _projects;

    public ExpenseCategoryService(IExpenseCategoryStore categories, IExpenseStore expenses, IProjectStore projects)
    {
        _categories = categories;
        _expenses = expenses;
        _projects = projects;
    }

    public async Task<IReadOnlyList<ExpenseCategoryResponse>> GetAllAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var counts = await _expenses.CountByCategoryAsync(projectId, cancellationToken);
        return (await _categories.GetAllAsync(projectId, cancellationToken))
            .Select(c => ToResponse(c, counts.GetValueOrDefault(c.Id)))
            .ToList();
    }

    public async Task<ExpenseCategoryResponse> AddAsync(
        Guid projectId, ExpenseCategoryRequest request, CancellationToken cancellationToken = default)
    {
        await _projects.GetAsync(projectId, cancellationToken);
        await ValidateAsync(projectId, request, Guid.Empty, cancellationToken);
        var position = await _categories.GetLastPositionAsync(projectId, cancellationToken) + 1;
        var category = new ExpenseCategory(Guid.CreateVersion7(), projectId, position, request.Name, request.Color, request.Kind);
        _categories.Add(category);
        await _categories.SaveChangesAsync(cancellationToken);
        return ToResponse(category, 0);
    }

    public async Task<ExpenseCategoryResponse> UpdateAsync(
        Guid id, ExpenseCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await FindAsync(id, cancellationToken);
        await ValidateAsync(category.ProjectId, request, id, cancellationToken);
        category.Edit(request.Name, request.Color, request.Kind);
        await _categories.SaveChangesAsync(cancellationToken);
        var counts = await _expenses.CountByCategoryAsync(category.ProjectId, cancellationToken);
        return ToResponse(category, counts.GetValueOrDefault(id));
    }

    public async Task DeleteAsync(Guid id, Guid? moveTo, CancellationToken cancellationToken = default)
    {
        var category = await FindAsync(id, cancellationToken);
        var others = (await _categories.GetAllAsync(category.ProjectId, cancellationToken)).Where(c => c.Id != id).ToList();
        if (others.Count == 0)
        {
            throw new InvalidRequestException(ErrorCode.LastCategory, "A project needs at least one category.");
        }

        var expenses = await _expenses.GetOfCategoryAsync(id, cancellationToken);
        if (expenses.Any(e => !e.IsDeleted) && others.All(c => c.Id != moveTo))
        {
            throw new InvalidRequestException(ErrorCode.CategoryInUse, "The category has expenses; choose another category for them.");
        }

        var target = others.FirstOrDefault(c => c.Id == moveTo) ?? others[^1];
        foreach (var expense in expenses)
        {
            expense.MoveToCategory(target.Id);
        }

        category.Delete();
        await _categories.SaveChangesAsync(cancellationToken);
    }

    private static ExpenseCategoryResponse ToResponse(ExpenseCategory category, int expenses)
    {
        return new ExpenseCategoryResponse
        {
            Id = category.Id,
            Name = category.Name,
            Color = category.Color,
            Kind = category.Kind,
            ExpenseCount = expenses,
        };
    }

    private async Task ValidateAsync(Guid projectId, ExpenseCategoryRequest request, Guid exceptId, CancellationToken cancellationToken)
    {
        var name = Checks.Name(request.Name, ExpenseCategory.MaxNameLength);
        Checks.Length(request.Color, ExpenseCategory.MaxColorLength);
        Checks.Known(request.Kind);
        var existing = await _categories.GetAllAsync(projectId, cancellationToken);
        if (existing.Any(c => c.Id != exceptId && string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidRequestException(ErrorCode.NameTaken, $"There is already a category called {name}.");
        }
    }

    private async Task<ExpenseCategory> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        return await _categories.FindAsync(id, cancellationToken) ?? throw new RecordNotFoundException($"Category {id} does not exist.");
    }
}
