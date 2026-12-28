using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Services;
using SilverMoon.Domain.Expenses;
using SilverMoon.Tests.Application.Fakes;

namespace SilverMoon.Tests.Application.Services;

public class ExpenseCategoryServiceTests
{
    private readonly FakeData _data = new();
    private readonly ExpenseCategoryService _service;

    public ExpenseCategoryServiceTests()
    {
        _service = new ExpenseCategoryService(new FakeExpenseCategoryStore(_data), new FakeExpenseStore(_data), new FakeProjectStore(_data));
    }

    [Fact]
    public async Task Delete_MovesTheExpenses_DeletedOnesIncluded()
    {
        _data.AddExpense("ფანერა", 100, category: _data.Formwork);
        _data.AddExpense("ფიცარი", 100, category: _data.Formwork).Delete();

        await _service.DeleteAsync(_data.Formwork.Id, _data.Wages.Id, TestContext.Current.CancellationToken);

        Assert.True(_data.Formwork.IsDeleted);
        Assert.All(_data.Expenses, e => Assert.Equal(_data.Wages.Id, e.CategoryId));
    }

    [Fact]
    public async Task Delete_AsksWhereTheExpensesGo()
    {
        _data.AddExpense("ფანერა", 100, category: _data.Formwork);

        var refused = await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.DeleteAsync(_data.Formwork.Id, null, TestContext.Current.CancellationToken));

        Assert.Equal(ErrorCode.CategoryInUse, refused.Code);
        Assert.False(_data.Formwork.IsDeleted);
    }

    [Fact]
    public async Task Delete_KeepsTheLastCategory()
    {
        foreach (var category in _data.Categories.Skip(1))
        {
            category.Delete();
        }

        var refused = await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.DeleteAsync(_data.Wages.Id, null, TestContext.Current.CancellationToken));

        Assert.Equal(ErrorCode.LastCategory, refused.Code);
    }

    [Fact]
    public async Task Add_RefusesANameThatExists_AndPutsANewOneLast()
    {
        var request = new ExpenseCategoryRequest { Name = "ხელფასი", Color = "blue", Kind = CategoryKind.Cost };

        var refused = await Assert.ThrowsAsync<InvalidRequestException>(
            () => _service.AddAsync(_data.Project.Id, request, TestContext.Current.CancellationToken));
        await _service.AddAsync(_data.Project.Id, request with { Name = "ეზო" }, TestContext.Current.CancellationToken);

        Assert.Equal(ErrorCode.NameTaken, refused.Code);
        Assert.Equal("ეზო", _data.Categories.MaxBy(c => c.Position)!.Name);
    }
}
