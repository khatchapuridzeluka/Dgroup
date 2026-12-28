using SilverMoon.Domain.Expenses;

namespace SilverMoon.Tests.Domain;

public class CategoryGuessTests
{
    [Theory]
    [InlineData("ხელფასი", "ბლოკი გოგიტა", DefaultCategories.Wages)]
    [InlineData("არმატურა Ф12", null, DefaultCategories.Rebar)]
    [InlineData("ცემენტი", null, DefaultCategories.Concrete)]
    [InlineData("წებოცემენტი", "70", DefaultCategories.Blocks)]
    [InlineData("ბლოკი", "შუქრი", DefaultCategories.Blocks)]
    [InlineData("ბლოკის მოწყობილობა", null, DefaultCategories.Tools)]
    [InlineData("ბეტონის ლურსმანი", null, DefaultCategories.Tools)]
    [InlineData("უსაფრთხოების ლენტა", null, DefaultCategories.Tools)]
    [InlineData("იზოლენტა", null, DefaultCategories.Installations)]
    [InlineData("ფანერა", "15 ფურცელი", DefaultCategories.Formwork)]
    [InlineData("მესხის ადგილი შეძენა", "მაია", DefaultCategories.Land)]
    [InlineData("მანქანა", "ბლოკი 6 რეისი", DefaultCategories.Machinery)]
    [InlineData("კაბელკანალი", null, DefaultCategories.Installations)]
    [InlineData("გელა", "პროცენტი", DefaultCategories.Interest)]
    [InlineData("თორნიკეს", null, DefaultCategories.Partners)]
    [InlineData("რაღაც ახალი", null, DefaultCategories.Other)]
    public void For_FindsTheCategoryFromTheWords(string name, string? supplier, string expected)
    {
        Assert.Equal(expected, CategoryGuess.For(name, supplier));
    }

    [Fact]
    public void DefaultCategories_HaveDifferentKeysAndNames()
    {
        Assert.Equal(DefaultCategories.All.Count, DefaultCategories.All.Select(c => c.Key).Distinct().Count());
        Assert.Equal(DefaultCategories.All.Count, DefaultCategories.All.Select(c => c.Name).Distinct().Count());
    }
}
