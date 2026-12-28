using System.Globalization;
using System.Text.RegularExpressions;
using SilverMoon.Application.Models;

namespace SilverMoon.Application.Import;

/// <summary>
/// Reads the journal's dates, which are typed by hand: "16.10.25", "06.02,2026", "15.16.08.2025", "29.02.2026", or last
/// year's number in January. The journal is kept day by day, so the dates around a wrong one show what it must have been.
/// </summary>
internal static partial class JournalDates
{
    private const int NearDays = 45;

    public static IReadOnlyList<JournalDate> Read(WorkbookSheet sheet, int firstRow)
    {
        var written = new List<(int Row, string Text, DateOnly? Date, int Day, int Month)>();
        for (var row = firstRow; row <= sheet.LastRow; row++)
        {
            if (sheet.Date('A', row) is { } date)
            {
                written.Add((row, Text(date), date, date.Day, date.Month));
            }
            else if (Parts(sheet.Words('A', row)) is { } parts)
            {
                written.Add((row, sheet.Words('A', row)!, Valid(parts.Year, parts.Month, parts.Day), parts.Day, parts.Month));
            }
        }

        var inOrder = LongestRun(written.Select(w => w.Date).ToList());
        var dates = new List<JournalDate>();
        for (var i = 0; i < written.Count; i++)
        {
            var (row, text, date, day, month) = written[i];
            var read = inOrder.Contains(i) ? date : null;
            if (read is null)
            {
                var before = Enumerable.Range(0, i).Reverse().Where(inOrder.Contains).Select(j => written[j].Date).FirstOrDefault();
                var after = Enumerable.Range(i + 1, written.Count - i - 1).Where(inOrder.Contains).Select(j => written[j].Date).FirstOrDefault();
                read = Repair(date, day, month, before, after);
            }

            if (read is not null)
            {
                dates.Add(new JournalDate
                {
                    Row = row, Written = text, Date = read.Value, IsRepaired = read != date || Numbers().Count(text) > 3,
                });
            }
        }

        return dates;
    }

    public static string Text(DateOnly date)
    {
        return date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
    }

    /// <summary>The last three numbers of the text: "15.16.08.2025" means the 15th and 16th of August, and the later day counts.</summary>
    public static (int Year, int Month, int Day)? Parts(string? text)
    {
        var numbers = Numbers().Matches(text ?? "").Select(m => int.Parse(m.ValueSpan, CultureInfo.InvariantCulture)).ToList();
        if (numbers.Count < 3)
        {
            return null;
        }

        var year = numbers[^1] < 100 ? 2000 + numbers[^1] : numbers[^1];
        return (year, numbers[^2], numbers[^3]);
    }

    public static DateOnly? Valid(int year, int month, int day)
    {
        return year is >= 2000 and <= 2100 && month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month)
            ? new DateOnly(year, month, day)
            : null;
    }

    private static DateOnly? Repair(DateOnly? written, int day, int month, DateOnly? before, DateOnly? after)
    {
        var near = before ?? after;
        if (near is null)
        {
            return written;
        }

        if (written is { } date && (IsNear(date, before) || IsNear(date, after)))
        {
            return date;
        }

        var low = before ?? after!.Value;
        var high = after ?? before!.Value;
        var possible = from year in Enumerable.Range(low.Year - 1, high.Year - low.Year + 3)
                       from candidate in new[] { Valid(year, month, day), Valid(year, month - 1, day), Valid(year, month + 1, day) }
                       where candidate is not null
                       orderby Outside(candidate.Value, low, high), candidate.Value.Month == month ? 0 : 1
                       select candidate;
        return possible.FirstOrDefault() is { } best && Outside(best, low, high) <= NearDays ? best : near;
    }

    private static bool IsNear(DateOnly date, DateOnly? other)
    {
        return other is not null && Math.Abs(date.DayNumber - other.Value.DayNumber) <= NearDays;
    }

    /// <summary>How many days a date is before the previous one or after the next one; 0 when it fits between them.</summary>
    private static int Outside(DateOnly date, DateOnly low, DateOnly high)
    {
        return Math.Max(0, Math.Max(low.DayNumber - date.DayNumber, date.DayNumber - high.DayNumber));
    }

    /// <summary>The positions of the longest series of dates that never goes back; the dates outside it are the suspicious ones.</summary>
    private static HashSet<int> LongestRun(IReadOnlyList<DateOnly?> dates)
    {
        var length = new int[dates.Count];
        var previous = new int[dates.Count];
        var last = -1;
        for (var i = 0; i < dates.Count; i++)
        {
            previous[i] = -1;
            if (dates[i] is null)
            {
                continue;
            }

            length[i] = 1;
            for (var j = 0; j < i; j++)
            {
                if (dates[j] <= dates[i] && length[j] + 1 > length[i])
                {
                    length[i] = length[j] + 1;
                    previous[i] = j;
                }
            }

            if (last < 0 || length[i] > length[last])
            {
                last = i;
            }
        }

        var run = new HashSet<int>();
        for (var i = last; i >= 0; i = previous[i])
        {
            run.Add(i);
        }

        return run;
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex Numbers();
}
