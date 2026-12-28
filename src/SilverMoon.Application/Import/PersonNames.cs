using System.Text.RegularExpressions;

namespace SilverMoon.Application.Import;

/// <summary>Compares the names people write for the same buyer: with and without a surname, with case endings, glued together.</summary>
internal static partial class PersonNames
{
    private const int ShortestStem = 3;

    private static readonly string[] Towns = ["თბილისი", "მარტვილი", "ბაღდათი", "ხონი", "ტყიბული", "ჭიათურა", "ქუთაისი", "ზესტაფონი"];

    private static readonly string[] FirstNames =
        ["მაია", "ლელა", "ნანა", "მზია", "თეონა", "მარინა", "სალომე", "გულნარა", "ნინო", "გიორგი", "დათო", "ზურა", "ლევანი"];

    private static readonly Dictionary<string, string> FullForms = new() { ["თემურ"] = "თეიმურაზ" };

    /// <summary>"თორნიკე(65.7კვ)" is თორნიკე, and "მაიაფირცხალავა" is მაია ფირცხალავა.</summary>
    public static string Clean(string written)
    {
        var name = string.Join(' ', InBrackets().Replace(written, " ").Split(' ', StringSplitOptions.RemoveEmptyEntries));
        var first = FirstNames.FirstOrDefault(f => name.StartsWith(f, StringComparison.Ordinal) && name.Length >= f.Length + 4);
        return first is null || name.Contains(' ') ? name : $"{first} {name[first.Length..]}";
    }

    /// <summary>The more complete of two names of one person; null when they are two people.</summary>
    public static string? Fuller(string name, string other)
    {
        var words = WithoutTowns(name);
        var otherWords = WithoutTowns(other);
        var (few, many) = words.Count <= otherWords.Count ? (words, otherWords) : (otherWords, words);
        if (!few.All(w => many.Any(m => AreSimilar(w, m))))
        {
            return null;
        }

        var isOtherFuller = words.Count == otherWords.Count ? WordCount(other) > WordCount(name) : otherWords.Count > words.Count;
        return isOtherFuller ? other : name;
    }

    /// <summary>Whether a word of a remark, such as "ბერიძემ" or "ლელამ", can be about somebody with this name.</summary>
    public static bool Mentions(string word, string name)
    {
        var isGivenTo = word.Length > ShortestStem && word.EndsWith('ს');
        return !isGivenTo && name.Split(' ').Any(part => AreSimilar(WithoutEnding(word), part));
    }

    private static bool AreSimilar(string one, string other)
    {
        var a = Stem(one);
        var b = Stem(other);
        if (a.Length < ShortestStem || b.Length < ShortestStem)
        {
            return a == b;
        }

        var common = a.Zip(b).TakeWhile(pair => pair.First == pair.Second).Count();
        return common == Math.Min(a.Length, b.Length)
               || common >= 5
               || (common >= 4 && Math.Abs(a.Length - b.Length) <= 1)
               || FullForms.GetValueOrDefault(a) == b
               || FullForms.GetValueOrDefault(b) == a;
    }

    /// <summary>The ending a name gets when its person did something: დანელიამ, დადიანმა.</summary>
    private static string WithoutEnding(string word)
    {
        if (word.Length > ShortestStem + 2 && word.EndsWith("მა", StringComparison.Ordinal))
        {
            return word[..^2];
        }

        return word.Length > ShortestStem && word.EndsWith('მ') ? word[..^1] : word;
    }

    private static string Stem(string word)
    {
        return word.Length > ShortestStem && word.EndsWith('ი') ? word[..^1] : word;
    }

    private static List<string> WithoutTowns(string name)
    {
        return name.Split(' ').Where(w => !Towns.Contains(w)).ToList();
    }

    private static int WordCount(string name)
    {
        return name.Split(' ').Length;
    }

    [GeneratedRegex(@"\([^)]*\)?")]
    private static partial Regex InBrackets();
}
