using SilverMoon.Application.Contracts;

namespace SilverMoon.Application.Import;

/// <summary>
/// Brings the spellings the workbook mixes to one, so that a search and a total find all of them. Only plain typing
/// mistakes are here; words the builders use are left alone.
/// </summary>
internal class Spelling
{
    private static readonly (string Wrong, string Right)[] Fixes =
    [
        ("ალმატურა", "არმატურა"),
        ("მავულუ1.2", "მავთული 1.2"),
        ("ტრქტორი", "ტრაქტორი"),
        ("საქენსიო", "საპენსიო"),
        ("ლუსმანი", "ლურსმანი"),
        ("ვინტილაცია", "ვენტილაცია"),
        ("ვივტილაცია", "ვენტილაცია"),
        ("კნაუი", "კნაუფი"),
        ("კნაფი", "კნაუფი"),
        ("ელქტრიკი", "ელექტრიკი"),
        ("ელტროობქ", "ელექტროობა"),
        ("ელეტრონაწილები", "ელექტრონაწილები"),
        ("ეიექტრო ტალი", "ელექტრო ტალი"),
        ("უსაპრთხოებისლენტა", "უსაფრთხოების ლენტა"),
        ("უსაპრთხოებისრემენი", "უსაფრთხოების რემენი"),
        ("ქროჟექტორი", "პროჟექტორი"),
        ("ფიქსატოორწები", "ფიქსატორები"),
        ("პიქსატორი", "ფიქსატორი"),
        ("კანალიზაცის", "კანალიზაციის"),
        ("დანახარჟი", "დანახარჯი"),
        ("მღიური მუშა", "დღიური მუშა"),
        ("რულერკა", "რულეტკა"),
        ("კრასკა-=ქაფი", "კრასკა=ქაფი"),
        ("ამობეჭვდა", "ამობეჭდვა"),
        ("ქპს", "ქსპ"),
        ("ავთოკაფელი", "ავთო კაფელი"),
        ("ავთოელექტრიკი", "ავთო ელექტრიკი"),
        ("გიორ გი", "გიორგი"),
        ("გიორგ ი", "გიორგი"),
        ("დგაების", "დგარების"),
        ("ქვიშ=", "ქვიშა="),
    ];

    private readonly Dictionary<(string Wrong, string Right), (int Count, string Cell)> _used = [];

    public string? Fix(string? text, string cell)
    {
        if (text is null)
        {
            return null;
        }

        foreach (var fix in Fixes)
        {
            if (text.Contains(fix.Wrong, StringComparison.Ordinal))
            {
                text = text.Replace(fix.Wrong, fix.Right, StringComparison.Ordinal);
                _used[fix] = _used.TryGetValue(fix, out var used) ? (used.Count + 1, used.Cell) : (1, cell);
            }
        }

        return text;
    }

    /// <summary>One note per mistake, the most frequent first, with the first cell it is in.</summary>
    public IEnumerable<ImportNote> Notes()
    {
        return _used
            .OrderByDescending(u => u.Value.Count)
            .Select(u => new ImportNote
            {
                Kind = ImportNoteKind.SpellingFixed,
                Cell = u.Value.Cell,
                Before = u.Key.Wrong,
                After = u.Key.Right,
                Count = u.Value.Count,
            });
    }
}
