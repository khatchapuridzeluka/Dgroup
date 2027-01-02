using System.Globalization;
using System.Text;
using BuildMore.Application.Contracts;
using BuildMore.Domain.Chat;
using BuildMore.Domain.Common;

namespace BuildMore.Application.WhatsApp;

/// <summary>A draft as a WhatsApp message. It is written from the stored draft and never by the model, so what is agreed to is what is saved.</summary>
internal static class DraftMessage
{
    /// <summary>The longest text WhatsApp takes above buttons.</summary>
    public const int MaxLength = 1_024;

    private const int MaxDetailLength = 120;

    public static (string Text, IReadOnlyList<WhatsAppButton> Buttons) Of(ExpenseDraftResponse draft)
    {
        return draft.State switch
        {
            ExpenseDraftState.Open => (Open(draft), [
                Button(draft, DraftButton.Confirm, WhatsAppText.Confirm), Button(draft, DraftButton.Discard, WhatsAppText.Discard)]),
            ExpenseDraftState.Saved => ($"{WhatsAppText.Saved}: {Title(draft)}", [Button(draft, DraftButton.Undo, WhatsAppText.Undo)]),
            ExpenseDraftState.Undone => ($"{WhatsAppText.Undone}: {Title(draft)}", []),
            ExpenseDraftState.Expired => (WhatsAppText.DraftExpired, []),
            _ => ($"{WhatsAppText.Discarded}: {Title(draft)}", []),
        };
    }

    private static string Open(ExpenseDraftResponse draft)
    {
        var lines = new StringBuilder("*ახალი ხარჯი*");
        var empty = new List<string>();
        Put("დასახელება", draft.Name);
        Put("თანხა", $"*{Money.Text(draft.Amount, draft.Currency)}*");
        Put("თარიღი", draft.Date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture));
        Put("სახე", draft.IsConstruction ? "სამშენებლო" : "არასამშენებლო");
        Put("კატეგორია", draft.IsNewCategory ? $"{draft.Category} (ახალი)" : draft.Category);
        Put("კომპანია / დეტალი", draft.Supplier);
        Put("ვინ გადაიხადა", draft.PaidBy);
        Put("გადახდის მეთოდი", Method(draft.Method));
        Put("შენიშვნა", draft.Note);
        if (empty.Count > 0)
        {
            lines.Append("\n\nარ არის მითითებული: ").Append(string.Join(", ", empty)).Append(". თუ გინდა, მომწერე და დავამატებ.");
        }

        return lines.ToString();

        void Put(string label, string? value)
        {
            if (value is null)
            {
                empty.Add(label);
            }
            else
            {
                lines.Append('\n').Append(label).Append(": ").Append(Shorten(value));
            }
        }
    }

    private static string? Method(PaymentMethod? method)
    {
        return method switch
        {
            PaymentMethod.Cash => "ნაღდი",
            PaymentMethod.Transfer => "გადარიცხვა",
            PaymentMethod.Card => "ბარათი",
            PaymentMethod.Mortgage => "იპოთეკა",
            _ => null,
        };
    }

    private static string Title(ExpenseDraftResponse draft)
    {
        return $"{Shorten(draft.Name)}, {Money.Text(draft.Amount, draft.Currency)}";
    }

    private static string Shorten(string value)
    {
        return value.Length <= MaxDetailLength ? value : value[..(MaxDetailLength - 1)] + "…";
    }

    private static WhatsAppButton Button(ExpenseDraftResponse draft, string action, string title)
    {
        return new WhatsAppButton { Id = new DraftButton { Action = action, DraftId = draft.Id, Version = draft.Version }.ToId(), Title = title };
    }
}
