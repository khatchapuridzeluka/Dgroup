namespace SilverMoon.Domain.Expenses;

/// <summary>
/// Guesses a category from the words people use for an expense. The first rule that matches wins, so the narrow ones come
/// first: "წებოცემენტი" is wall material although it contains "ცემენტი".
/// </summary>
public static class CategoryGuess
{
    private static readonly Dictionary<string, string> WholeNames = new()
    {
        ["გელა"] = DefaultCategories.Partners,
        ["გელას"] = DefaultCategories.Partners,
        ["თორნიკეს"] = DefaultCategories.Partners,
        ["თორნიკემ"] = DefaultCategories.Partners,
        ["ეკას"] = DefaultCategories.Partners,
        ["ნინის"] = DefaultCategories.Selling,
        ["ბანკი"] = DefaultCategories.Interest,
        ["დენი"] = DefaultCategories.Utilities,
        ["წყალი"] = DefaultCategories.Utilities,
        ["გაზი"] = DefaultCategories.Utilities,
        ["გაზები"] = DefaultCategories.Utilities,
        ["ჭა"] = DefaultCategories.Utilities,
        ["მიწა"] = DefaultCategories.Concrete,
        ["ბეტონი"] = DefaultCategories.Concrete,
        ["ჯუმბერი"] = DefaultCategories.Wages,
        ["ჯუმბერის"] = DefaultCategories.Wages,
        ["ელექტრიკი"] = DefaultCategories.Wages,
        ["ბლოკის"] = DefaultCategories.Tools,
        ["დანა"] = DefaultCategories.Tools,
        ["კრანი"] = DefaultCategories.Machinery,
        ["ნოვა"] = DefaultCategories.Finishing,
        ["ტოლი"] = DefaultCategories.Finishing,
        ["სხვა"] = DefaultCategories.Other,
    };

    private static readonly (string Category, string[] Words)[] Rules =
    [
        (DefaultCategories.Interest, ["პროცენტ"]),
        (DefaultCategories.Land, ["ადგილი შეძენ", "ადგილის შეძენ", "მიწის შეძენ", "ნაკვეთ"]),
        (DefaultCategories.Selling, ["რეკლამ", "საკომისიო"]),
        (DefaultCategories.Wages, ["ხელფას", "დღიური მუშ", "პრემია"]),
        (DefaultCategories.Taxes, ["საპენსიო", "საშემოსავლო", "დღგ", "გადასახად"]),
        (DefaultCategories.Documents,
            ["პროექტი", "არქიტექტორ", "კონსტრუქტორ", "გეოლოგ", "გეოდეზ", "ნოტარიუს", "რეესტრ", "საბუთ", "დადგენილებ", "ნებართვ",
             "აზომვით", "ამობეჭდ", "ეტაპებ", "სამხარაულ", "ბეჭედ", "მოსაკრებელ"]),
        (DefaultCategories.Utilities,
            ["გაზის მილ", "წყალკანალ", "ენერგოპრო", "სილქნეტ", "ჭის თავსახურ", "კომუნიკაცი"]),
        (DefaultCategories.Tools,
            ["უსაფრთხო", "მინის სითხ", "ბეტონის ლურსმან", "ბეტონის ფისტალეტ", "ბლოკის მოწყობილობ", "ქაფჩ", "ფისტალეტ", "შლანგ", "ნასოს", "ბარგალკ"]),
        (DefaultCategories.Machinery,
            ["მანქან", "ტრაქტორ", "პომპ", "ბობკატ", "მანიპულატორ", "ბენზინ", "ტაქს", "კატლავან", "დემონტაჟ", "ნაგავ", "ჩამოტან"]),
        (DefaultCategories.Openings, ["ვიტრაჟ", "კარებ", "კარი", "მოაჯირ", "მინა", "მინებ", "ლიფტ", "საკეტ"]),
        (DefaultCategories.Formwork,
            ["ფანერ", "ფიცარ", "კოჭ", "დგარ", "ხის მასალ", "ხარაჩ", "დანგრატ", "ყალიბ", "ყვავილ", "იჯარა", "ლურკ", "თითის", "ჯითის"]),
        (DefaultCategories.Rebar,
            ["არმატურ", "გლინულ", "მავთულ", "მავულ", "კატანკ", "მილკვადრატ", "ვიაზან", "ელექტროდ", "შპესე", "პლასმასი", "პლასმასები",
             "ფიქსატ"]),
        (DefaultCategories.Blocks, ["წებოცემენტ", "ბლოკი", "აგურ"]),
        (DefaultCategories.Installations,
            ["კაბელ", "სადენ", "სანტექნიკ", "მილებ", "ტრუბ", "ვენტილაც", "ნათურ", "სენსორ", "კანალიზაც", "ელექტრ",
             "პროჟექტორ", "სოჩიკ", "კარობკ", "კლიფს", "ხამუტ", "რეფრექტორ", "შურფავოდ", "ტრაინიკ", "იზოლენტ"]),
        (DefaultCategories.Finishing,
            ["იზოლაც", "კრასკ", "მეტლახ", "კაფელ", "გრუნტ", "ფუგ", "ქსპ", "გიპერ", "სტიაშკ", "ტოლის", "პრაიმერ", "ფასად", "ლესვ",
             "მაიაკ", "კნაუფ", "გიფსო", "მემბრან", "უგოლნიკ", "კუთხე", "ლისტ", "ციტადელ", "გორგია", "ჟოლოპ", "გერმეტიკ", "დაისონ",
             "ბადე", "სეტკ", "ლენტა", "ქაფი", "კატოკ"]),
        (DefaultCategories.Concrete, ["ბეტონი", "ცემენტ", "ქვიშ", "კენჭ", "ბალასტ", "პემზ"]),
        (DefaultCategories.Tools,
            ["ლურსმან", "შურუფ", "სვერლ", "ძაფ", "ხერხ", "ჩაქუჩ", "ურიკ", "კასკ", "ბოქლომ", "მეშოკ", "ვალინკ", "დამაგრძელებელ", "დამცავ",
             "ხელთათმან", "ფერჩათქ", "საღუნ", "პრეფერატორ", "თარაზო", "რულეტკ", "პილასოს", "ვედრ", "ცოცხ", "მიქსერ", "აფთიაქ",
             "მაკლავიც", "საპეცოვკ", "ჩებურეშკ", "კიბე", "ვიბრატორ", "ლაზერ", "მარკერ", "შპატელ", "საშპაკლავ", "როხლ",
             "ტაოტ", "ლაფათქ", "კაჭკ", "ნაჯახ", "ცელოფან", "სკოჩ", "სკოპ", "ბაწარ", "ბუბკ", "საბრიზგავ", "დუბელ", "ენკერ", "სამაგრ",
             "ჩოთქ", "ტრიაპკ", "საწმენდ", "კლუჩ", "ნასატკ", "რეზაკ", "ბოლტ", "ჟგუტ", "კალათ", "ფანრ", "ხელაჩ", "ზეთი",
             "მაღაზია"]),
    ];

    public static string For(string name, string? supplier)
    {
        var text = name.Trim();
        if (supplier is not null && supplier.Contains("პროცენტ", StringComparison.Ordinal))
        {
            return DefaultCategories.Interest;
        }

        if (WholeNames.TryGetValue(text, out var known))
        {
            return known;
        }

        foreach (var (category, words) in Rules)
        {
            if (words.Any(word => text.Contains(word, StringComparison.Ordinal)))
            {
                return category;
            }
        }

        return DefaultCategories.Other;
    }
}
