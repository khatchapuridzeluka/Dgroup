using System.ComponentModel;
using System.Text;
using BuildMore.Application.Contracts;
using BuildMore.Application.Exceptions;
using BuildMore.Application.Interfaces.Services;
using BuildMore.Application.Services;
using BuildMore.Domain.Chat;
using BuildMore.Domain.Common;
using BuildMore.Domain.Expenses;

namespace BuildMore.Application.Tools;

/// <summary>Writes down expenses for the person to agree to. Nothing here saves an expense: only the person's own press of the button does.</summary>
public class DraftTools
{
    private const string Cleared = "-";

    private readonly IExpenseCategoryService _categories;
    private readonly ChatContext _context;
    private readonly TimeProvider _timeProvider;

    public DraftTools(IExpenseCategoryService categories, ChatContext context, TimeProvider timeProvider)
    {
        _categories = categories;
        _context = context;
        _timeProvider = timeProvider;
    }

    [AgentTool("draft_expense")]
    [Description(
        "Writes down one expense as a draft, or changes a draft. It saves nothing: the app shows the draft under your answer with the "
        + "buttons that save it or throw it away. Call it as soon as somebody asks to add an expense, also when something is missing; "
        + "the result says which required fields to ask for. Pass only what the person said and leave out the rest. To change or "
        + "complete a draft pass its number and only the fields that change; with the number alone it is shown again. \"-\" empties an optional field. One call per expense.")]
    public async Task<string> DraftExpenseAsync(
        [Description("The number of the draft to change; leave out for a new expense")] int? draft = null,
        [Description("What the money was spent on, in the person's words, for example ცემენტი")] string? name = null,
        [Description("The amount exactly as said, without the currency; negative only when money came back")] decimal? amount = null,
        [Description("GEL or USD; GEL when left out")] string? currency = null,
        [Description("The day it was spent, yyyy-MM-dd; today when left out")] string? date = null,
        [Description("The category's name; leave out when the person did not say one")] string? category = null,
        [Description("true only when the person confirmed that the category is new")] bool? newCategory = null,
        [Description("The company or worker who was paid, or a detail such as the quantity")] string? supplier = null,
        [Description("construction or other; construction when left out")] string? kind = null,
        [Description("Who paid it")] string? payer = null,
        [Description("cash, transfer or card")] string? method = null,
        [Description("A note")] string? note = null,
        CancellationToken cancellationToken = default)
    {
        if (!_context.TryCall("draft_expense"))
        {
            return ToolText.TooManyCalls;
        }

        DraftInProgress? existing = null;
        if (draft is { } number)
        {
            existing = _context.Drafts.FirstOrDefault(d => d.Number == number);
            if (existing is null || !CanChange(existing))
            {
                return Refused(number, existing);
            }
        }

        var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
        var values = existing?.Values ?? new ExpenseDraftValues { Date = today };
        if (!ToolText.TryDate(date, out var day))
        {
            return "Not drafted: write the date as yyyy-MM-dd.";
        }

        if (Word(currency) is { } money)
        {
            if (!Enum.TryParse<Currency>(money, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
            {
                return "Not drafted: currency must be GEL or USD.";
            }

            values = values with { Currency = parsed };
        }

        if (Word(kind) is { } sort)
        {
            if (sort is not ("construction" or "other"))
            {
                return "Not drafted: kind must be construction or other.";
            }

            values = values with { IsConstruction = sort == "construction" };
        }

        if (Word(method) is { } way)
        {
            PaymentMethod? chosen = way switch
            {
                "cash" => PaymentMethod.Cash,
                "transfer" => PaymentMethod.Transfer,
                "card" => PaymentMethod.Card,
                _ => null,
            };
            if (chosen is null && way != Cleared)
            {
                return "Not drafted: method must be cash, transfer or card.";
            }

            values = values with { Method = chosen };
        }

        if (Text.OrNull(category) is { } wanted)
        {
            var (found, problem) = await CategoryAsync(wanted, newCategory == true, cancellationToken);
            if (problem is not null)
            {
                return problem;
            }

            values = values with { Category = found };
        }

        values = values with
        {
            Name = Text.OrNull(name) is { } given && given != Cleared ? given : values.Name,
            Amount = amount is { } sum ? Checks.Cents(sum) : values.Amount,
            Date = day ?? values.Date,
            Supplier = Changed(supplier, values.Supplier),
            PaidBy = Changed(payer, values.PaidBy),
            Note = Changed(note, values.Note),
        };
        try
        {
            Check(values);
        }
        catch (InvalidRequestException ex)
        {
            return "Not drafted: " + ex.Message;
        }

        if (existing is null)
        {
            existing = _context.AddDraft(values);
        }
        else
        {
            existing.Values = values;
            existing.State = ExpenseDraftState.Open;
            existing.IsTouched = true;
        }

        return values.IsComplete()
            ? Line(existing) + "\nIt is shown to the person under your answer with the buttons თანხმობა and წაშლა, and with the optional fields "
                + "that are still empty. It is not saved until they press თანხმობა."
            : Line(existing) + "\nIt is not shown yet. Ask the person for what is missing.";
    }

    [AgentTool("discard_draft")]
    [Description("Throws away a draft the person no longer wants, before it is saved. It cannot delete a saved expense.")]
    public string DiscardDraft([Description("The draft's number")] int draft)
    {
        if (!_context.TryCall("discard_draft"))
        {
            return ToolText.TooManyCalls;
        }

        var existing = _context.Drafts.FirstOrDefault(d => d.Number == draft);
        if (existing is null || !CanChange(existing))
        {
            return Refused(draft, existing);
        }

        existing.State = ExpenseDraftState.Discarded;
        existing.IsTouched = true;
        return $"Draft {draft} is discarded.";
    }

    /// <summary>The part of the prompt that tells the model what became of the drafts, since the buttons are pressed without it.</summary>
    internal static string Describe(IReadOnlyList<DraftInProgress> drafts)
    {
        if (drafts.Count == 0)
        {
            return "";
        }

        const int newest = 10;
        var text = new StringBuilder("## Drafts of expenses in this conversation\n\nAs they are now, whatever earlier messages say:\n");
        foreach (var draft in drafts.TakeLast(newest))
        {
            text.Append("\n- ").Append(Line(draft));
        }

        return text.ToString();
    }

    private static string Line(DraftInProgress draft)
    {
        var values = draft.Values;
        var given = new List<string>();
        var missing = new List<string>();
        var empty = new List<string>();
        Put(values.Name, "name", missing);
        Put(values.Amount is { } amount ? ToolText.Money(amount, values.Currency) : null, "amount", missing);
        given.Add($"date {ToolText.Date(values.Date)}");
        given.Add($"kind {(values.IsConstruction ? "construction" : "other")}");
        Put(values.Category, "category", empty);
        Put(values.Supplier, "supplier", empty);
        Put(values.PaidBy, "payer", empty);
        Put(values.Method?.ToString().ToLowerInvariant(), "method", empty);
        Put(values.Note, "note", empty);
        var state = draft.State switch
        {
            ExpenseDraftState.Saved => "saved as an expense",
            ExpenseDraftState.Discarded => "discarded",
            ExpenseDraftState.Undone => "was saved and then undone",
            ExpenseDraftState.Expired => "open, but too old to be saved until it is shown again",
            _ => "open, not saved",
        };
        return $"Draft {draft.Number} ({state}): {string.Join("; ", given)}."
            + (missing.Count == 0 ? "" : $" Required and missing: {string.Join(", ", missing)}.")
            + (empty.Count == 0 ? "" : $" Optional and empty: {string.Join(", ", empty)}.");

        void Put(string? value, string field, List<string> otherwise)
        {
            if (value is null)
            {
                otherwise.Add(field);
            }
            else
            {
                given.Add($"{field} {value.ReplaceLineEndings(" ")}");
            }
        }
    }

    private static bool CanChange(DraftInProgress draft)
    {
        return draft.State is ExpenseDraftState.Open or ExpenseDraftState.Expired;
    }

    private static string Refused(int number, DraftInProgress? draft)
    {
        return draft?.State switch
        {
            null => $"Not done: there is no draft {number}.",
            ExpenseDraftState.Saved => $"Not done: draft {number} is already saved as an expense. The person can press გაუქმება under it, "
                + "or change it on the page ხარჯები.",
            _ => $"Not done: draft {number} is discarded. Make a new one if the person wants it after all.",
        };
    }

    private static string? Word(string? value)
    {
        return Text.OrNull(value)?.ToLowerInvariant();
    }

    private static string? Changed(string? given, string? current)
    {
        var text = Text.OrNull(given);
        return text is null ? current : text == Cleared ? null : text;
    }

    private static void Check(ExpenseDraftValues values)
    {
        Checks.Length(values.Name, Expense.MaxNameLength);
        if (values.Amount is { } amount)
        {
            Checks.Amount(amount);
        }

        Checks.Date(values.Date);
        Checks.Length(values.Category, ExpenseCategory.MaxNameLength);
        Checks.Length(values.Supplier, Expense.MaxSupplierLength);
        Checks.Length(values.PaidBy, Expense.MaxPaidByLength);
        Checks.Length(values.Note, Expense.MaxNoteLength);
    }

    private async Task<(string? Name, string? Problem)> CategoryAsync(string wanted, bool mayBeNew, CancellationToken cancellationToken)
    {
        if (wanted == Cleared)
        {
            return (null, null);
        }

        IReadOnlyList<ExpenseCategoryResponse> categories = await _categories.GetAllAsync(_context.ProjectId, cancellationToken);
        var exact = categories.FirstOrDefault(c => string.Equals(c.Name, wanted, StringComparison.OrdinalIgnoreCase));
        if (exact is not null)
        {
            return (exact.Name, null);
        }

        if (mayBeNew)
        {
            return (wanted, null);
        }

        var similar = categories.Where(c => c.Name.Contains(wanted, StringComparison.CurrentCultureIgnoreCase)).ToList();
        return similar.Count == 1
            ? (similar[0].Name, null)
            : (null, $"Not drafted: {(similar.Count == 0 ? "no" : "more than one")} category matches '{wanted}'. The categories are: "
                + string.Join(", ", categories.Select(c => c.Name)) + ". If one of them is clearly the same word, use it. Otherwise draft the "
                + "expense without a category and ask the person whether to add a new one; pass newCategory only after they say yes.");
    }
}
