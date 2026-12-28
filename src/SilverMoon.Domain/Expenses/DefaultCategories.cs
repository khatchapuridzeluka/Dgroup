namespace SilverMoon.Domain.Expenses;

public static class DefaultCategories
{
    public const string Wages = "wages";
    public const string Concrete = "concrete";
    public const string Rebar = "rebar";
    public const string Blocks = "blocks";
    public const string Formwork = "formwork";
    public const string Openings = "openings";
    public const string Installations = "installations";
    public const string Finishing = "finishing";
    public const string Machinery = "machinery";
    public const string Tools = "tools";
    public const string Utilities = "utilities";
    public const string Documents = "documents";
    public const string Taxes = "taxes";
    public const string Land = "land";
    public const string Selling = "selling";
    public const string Other = "other";
    public const string Interest = "interest";
    public const string Partners = "partners";

    public static readonly IReadOnlyList<DefaultCategory> All =
    [
        new() { Key = Wages, Name = "ხელფასი", Color = "blue" },
        new() { Key = Concrete, Name = "ბეტონი, ცემენტი, ქვიშა", Color = "gray" },
        new() { Key = Rebar, Name = "არმატურა და ლითონი", Color = "teal" },
        new() { Key = Blocks, Name = "ბლოკი და კედლები", Color = "orange" },
        new() { Key = Formwork, Name = "ყალიბი და ხარაჩო", Color = "yellow" },
        new() { Key = Openings, Name = "კარ-ფანჯარა და ლიფტი", Color = "purple" },
        new() { Key = Installations, Name = "ელექტრო და სანტექნიკა", Color = "lime" },
        new() { Key = Finishing, Name = "მოპირკეთება", Color = "magenta" },
        new() { Key = Machinery, Name = "ტექნიკა და ტრანსპორტი", Color = "green" },
        new() { Key = Tools, Name = "ინსტრუმენტი და წვრილმანი", Color = "gray" },
        new() { Key = Utilities, Name = "კომუნიკაციები", Color = "teal" },
        new() { Key = Documents, Name = "პროექტი და საბუთები", Color = "blue" },
        new() { Key = Taxes, Name = "გადასახადები", Color = "red" },
        new() { Key = Land, Name = "მიწის შეძენა", Color = "lime" },
        new() { Key = Selling, Name = "გაყიდვის ხარჯი", Color = "orange" },
        new() { Key = Other, Name = "სხვა", Color = "gray" },
        new() { Key = Interest, Name = "პროცენტი და ბანკი", Color = "purple", Kind = CategoryKind.Financing },
        new() { Key = Partners, Name = "პარტნიორებზე გაცემული", Color = "magenta", Kind = CategoryKind.Financing },
    ];
}
