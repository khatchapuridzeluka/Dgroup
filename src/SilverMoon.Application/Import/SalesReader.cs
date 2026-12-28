using System.Globalization;
using System.Text.RegularExpressions;
using SilverMoon.Application.Contracts;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Calculations;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Import;

/// <summary>
/// Reads the sales sheet: one row per apartment with its price, buyer and payments, and under and beside them the
/// commercial space, the parking spots, the utility fees, the VAT and the bank amounts.
/// </summary>
internal static partial class SalesReader
{
    public const string Registered = "გაფორმებული";
    public const string Mortgage = "იპოთეკა";

    private const char FirstPayment = 'K';
    private const char LastPayment = 'T';
    private const int UsualPerFloor = 10;
    private const string CompanyInWorkbook = "შპს.დ გრუპი";
    private const string Company = "შპს დ. გრუპი";
    private const string CompanyTaxId = "405730847";

    public static ImportedSales Read(WorkbookSheet sheet, Register? register, List<ImportNote> notes)
    {
        var apartments = Rows(sheet)
            .Select(row => (Row: row, Number: SheetFinder.ApartmentNumber(sheet.Words('C', row))))
            .Where(a => a.Number is not null)
            .Select(a => Unit(sheet, a.Row, UnitType.Apartment, a.Number!.Value, register, notes))
            .ToList();
        var commercial = Commercial(sheet, register, notes);
        var units = WithFloors(apartments, commercial.Count > 0 ? 2 : 1).Concat(commercial).Concat(Parking(sheet)).ToList();
        var (withAccounting, totalsRow) = WithAccounting(sheet, units);
        var (withBank, bankTotalRow, withoutName) = WithBank(sheet, withAccounting, notes);

        return new ImportedSales
        {
            Sheet = sheet,
            Register = register,
            Project = Project(sheet) with { BankTarget = register?.BankTarget },
            Units = withBank,
            AccountingTotalsRow = totalsRow,
            BankTotalRow = bankTotalRow,
            BankWithoutName = withoutName,
            UtilityFund = totalsRow is null ? null : UtilityFund(sheet, totalsRow.Value),
        };
    }

    private static IEnumerable<int> Rows(WorkbookSheet sheet)
    {
        return Enumerable.Range(1, sheet.LastRow);
    }

    private static ImportedUnit Unit(
        WorkbookSheet sheet, int row, UnitType type, int number, Register? register, List<ImportNote> notes)
    {
        var registered = register?.Units.GetValueOrDefault((type, number));
        var price = sheet.Number('I', row) is > 0 and var written ? Money.Round(written) : (decimal?)null;
        return new ImportedUnit
        {
            Type = type,
            Number = number,
            Floor = type == UnitType.Commercial ? 1 : null,
            Area = sheet.Number('E', row) is > 0 and var area ? Money.Round(area) : registered?.Area,
            Price = price,
            Deal = sheet.Words('J', row) is { } buyer ? Deal(sheet, row, buyer, price, register, registered, notes) : null,
        };
    }

    private static ImportedDeal Deal(
        WorkbookSheet sheet, int row, string written, decimal? price, Register? register, RegisterRow? registered, List<ImportNote> notes)
    {
        var name = PersonNames.Clean(written);
        var fuller = registered?.Buyer is null ? name : PersonNames.Fuller(name, registered.Buyer);
        string? note = null;
        if (fuller is null)
        {
            note = $"{register!.SheetName}: {registered!.Buyer}";
            notes.Add(new ImportNote
            {
                Kind = ImportNoteKind.BuyerDiffers, Cell = sheet.Address('J', row), Before = name, After = registered.Buyer,
            });
        }

        var states = PaymentColumns().Select(column => sheet.Words(column, row)).ToList();
        return new ImportedDeal
        {
            Kind = price is null ? DealKind.Barter : DealKind.Sale,
            BuyerName = fuller ?? name,
            Names = new[] { name, registered?.Buyer }.OfType<string>().Distinct().ToList(),
            Phone = Phone(sheet.Text('A', row)),
            Price = price ?? 0,
            IsMortgage = states.Contains(Mortgage) || registered?.IsMortgage == true,
            IsRegistered = states.Contains(Registered) || registered?.IsRegistered == true,
            Note = note,
            BankPlanned = registered?.BankPlanned,
            Payments = Payments(sheet, row),
        };
    }

    /// <summary>
    /// One cell between two payments may be empty. After a word or two empty cells come the numbers of the tables beside the
    /// apartments, which are not payments.
    /// </summary>
    private static IReadOnlyList<ImportedPayment> Payments(WorkbookSheet sheet, int row)
    {
        var payments = new List<ImportedPayment>();
        var wasEmpty = false;
        foreach (var column in PaymentColumns())
        {
            if (sheet.Number(column, row) is { } amount)
            {
                payments.Add(new ImportedPayment { Amount = Money.Round(amount), Source = sheet.Address(column, row) });
                wasEmpty = false;
            }
            else if (wasEmpty || sheet.Text(column, row) is not null)
            {
                break;
            }
            else
            {
                wasEmpty = true;
            }
        }

        return payments;
    }

    private static IEnumerable<char> PaymentColumns()
    {
        for (var column = FirstPayment; column <= LastPayment; column++)
        {
            yield return column;
        }
    }

    private static string? Phone(string? written)
    {
        var digits = new string((written ?? "").Where(char.IsAsciiDigit).ToArray());
        return digits.Length == 9 ? $"{digits[..3]} {digits[3..5]} {digits[5..7]} {digits[7..]}" : Text.OrNull(written);
    }

    /// <summary>The areas repeat from floor to floor, so the first apartment as large as N1 starts the next floor.</summary>
    private static IEnumerable<ImportedUnit> WithFloors(IReadOnlyList<ImportedUnit> apartments, int firstFloor)
    {
        var first = apartments.FirstOrDefault(a => a.Number == 1);
        var next = apartments
            .Where(a => a.Number > 1 && a.Area is not null && a.Area == first?.Area)
            .OrderBy(a => a.Number)
            .FirstOrDefault();
        var perFloor = next is null ? UsualPerFloor : next.Number - 1;
        return apartments.Select(a => a with { Floor = firstFloor + (a.Number - 1) / perFloor });
    }

    private static List<ImportedUnit> Commercial(WorkbookSheet sheet, Register? register, List<ImportNote> notes)
    {
        var units = Rows(sheet)
            .Where(row => sheet.Words('C', row)?.StartsWith('N') == true && sheet.Number('I', row) is not null)
            .Select(row => Unit(sheet, row, UnitType.Commercial, SheetFinder.Number(sheet.Words('C', row)) ?? 1, register, notes))
            .ToList();
        var whole = Rows(sheet).FirstOrDefault(row => sheet.Words('C', row) == "კომერციული" && sheet.Number('I', row) is > 0);
        var perM2 = whole > 0 && sheet.Number('E', whole) is > 0 and var area ? sheet.Number('I', whole) / area : null;
        var others = (register?.Units ?? new Dictionary<(UnitType, int), RegisterRow>())
            .Where(u => u.Key.Type == UnitType.Commercial && units.All(known => known.Number != u.Key.Number))
            .Select(u => new ImportedUnit
            {
                Type = UnitType.Commercial,
                Number = u.Key.Number,
                Floor = 1,
                Area = u.Value.Area,
                Price = perM2 is null || u.Value.Area is null ? null : Money.Round(perM2.Value * u.Value.Area.Value),
            });
        return units.Concat(others).OrderBy(u => u.Number).ToList();
    }

    private static IEnumerable<ImportedUnit> Parking(WorkbookSheet sheet)
    {
        var row = Rows(sheet).FirstOrDefault(r => sheet.Words('C', r) == "ავტოსადგომი" && sheet.Number('F', r) is > 0);
        if (row == 0)
        {
            return [];
        }

        var count = (int)sheet.Number('F', row)!.Value;
        var price = sheet.Number('I', row) is > 0 and var total ? Money.Round(total / count) : (decimal?)null;
        var owners = Rows(sheet)
            .Select(r => (Number: SheetFinder.Number(sheet.Words('N', r)), Owner: sheet.Words('O', r)))
            .Where(o => o.Number is not null && o.Owner is not null)
            .GroupBy(o => o.Number!.Value)
            .ToDictionary(g => g.Key, g => g.First().Owner!);
        return Enumerable.Range(1, count).Select(number => new ImportedUnit
        {
            Type = UnitType.Parking,
            Number = number,
            Price = price,
            Deal = owners.TryGetValue(number, out var owner)
                ? new ImportedDeal
                {
                    Kind = DealKind.Reservation,
                    BuyerName = PersonNames.Clean(owner),
                    Names = [PersonNames.Clean(owner)],
                    Note = Apartment().Match(owner) is { Success: true } match ? $"ბინა N{match.Groups[1].Value}" : null,
                }
                : null,
        });
    }

    private static (IReadOnlyList<ImportedUnit> Units, int? TotalsRow) WithAccounting(WorkbookSheet sheet, IReadOnlyList<ImportedUnit> units)
    {
        var rows = Rows(sheet)
            .Select(row => (Row: row, Unit: AccountingUnit(sheet, row)))
            .Where(r => r.Unit is not null)
            .ToDictionary(r => r.Unit!.Value, r => r.Row);
        if (rows.Count == 0)
        {
            return (units, null);
        }

        var usualFee = rows.Values
            .Select(row => sheet.Number('F', row))
            .Where(fee => fee is > 0)
            .GroupBy(fee => fee)
            .OrderByDescending(g => g.Count())
            .FirstOrDefault()?.Key;
        var last = rows.Values.Max();
        var totalsRow = Enumerable.Range(last + 1, Math.Max(0, sheet.LastRow - last)).FirstOrDefault(row => sheet.Number('F', row) is not null);
        var result = units
            .Select(unit => unit.Deal is { } deal && rows.TryGetValue((unit.Type, unit.Number), out var row)
                ? unit with { Area = unit.Area ?? sheet.Number('C', row), Deal = Accounting(sheet, row, deal, usualFee) }
                : unit)
            .ToList();
        return (result, totalsRow == 0 ? null : totalsRow);
    }

    private static (UnitType Type, int Number)? AccountingUnit(WorkbookSheet sheet, int row)
    {
        if (SheetFinder.ApartmentNumber(sheet.Words('D', row)) is { } apartment)
        {
            return (UnitType.Apartment, apartment);
        }

        return sheet.Words('C', row) == "კომერციული" && sheet.Number('B', row) is { } number ? (UnitType.Commercial, (int)number) : null;
    }

    private static ImportedDeal Accounting(WorkbookSheet sheet, int row, ImportedDeal deal, decimal? usualFee)
    {
        var paid = sheet.Number('F', row) is > 0 and var fee ? fee : (decimal?)null;
        var owes = paid is null && sheet.Number('G', row) == 1;
        var remark = sheet.Number('M', row) is { } amount
            ? $"{amount.ToString("#,0.##", CultureInfo.InvariantCulture)} ₾ {sheet.Words('N', row)} ({sheet.Address('M', row)})"
            : null;
        return deal with
        {
            UtilityFee = paid ?? (owes ? usualFee : null),
            IsUtilityFeePaid = paid is not null,
            VatPaid = sheet.Number('H', row) is > 0 and var vatPaid ? Money.Round(vatPaid) : null,
            VatPeriod = sheet.Words('I', row)?.Replace("ოქტ0მბერი", "ოქტომბერი", StringComparison.Ordinal),
            VatPending = sheet.Number('K', row) is > 0 and var vatPending ? Money.Round(vatPending) : null,
            Note = Text.OrNull(string.Join(" · ", new[] { deal.Note, remark }.OfType<string>())),
        };
    }

    private static (IReadOnlyList<ImportedUnit> Units, int? TotalRow, decimal WithoutName) WithBank(
        WorkbookSheet sheet, IReadOnlyList<ImportedUnit> units, List<ImportNote> notes)
    {
        var header = Rows(sheet).FirstOrDefault(row => sheet.Words('S', row) == "ბანკში");
        if (header == 0)
        {
            return (units, null, 0);
        }

        var result = units.ToList();
        decimal total = 0;
        decimal withoutName = 0;
        for (var row = header + 1; row <= sheet.LastRow; row++)
        {
            if (sheet.Number('S', row) is not { } amount)
            {
                continue;
            }

            if (amount == total)
            {
                return (result, row, withoutName);
            }

            total += amount;
            var index = sheet.Words('T', row) is { } name ? BuyerClues.Read(name).Find(result) : null;
            if (index is null)
            {
                withoutName += amount;
                notes.Add(new ImportNote
                {
                    Kind = ImportNoteKind.BankAmountWithoutName,
                    Cell = sheet.Address('S', row),
                    Before = sheet.Words('T', row),
                    Amount = amount,
                    Currency = Currency.USD,
                });
                continue;
            }

            var unit = result[index.Value];
            result[index.Value] = unit with { Deal = unit.Deal! with { BankAmount = (unit.Deal.BankAmount ?? 0) + Money.Round(amount) } };
        }

        return (result, null, withoutName);
    }

    private static ImportedCalculation? UtilityFund(WorkbookSheet sheet, int totalsRow)
    {
        var collected = sheet.Number('F', totalsRow)!.Value;
        var lines = new List<CalculationLine> { new() { Name = "შეგროვილი კომუნალური", Amount = Money.Round(collected) } };
        var left = collected;
        for (var row = totalsRow + 1; sheet.Number('F', row) is { } amount; row++)
        {
            if (amount == left)
            {
                return new ImportedCalculation { Name = "კომუნალური თანხა", Currency = Currency.GEL, Lines = lines };
            }

            left -= amount;
            lines.Add(new CalculationLine { Name = $"დახარჯული ({sheet.Address('F', row)})", Amount = -Money.Round(amount) });
        }

        return null;
    }

    private static ImportedProject Project(WorkbookSheet sheet)
    {
        var rows = Enumerable.Range(1, Math.Min(sheet.LastRow, 10)).ToList();
        var address = rows.Select(row => sheet.Words('G', row)).FirstOrDefault(t => t?.Contains("ქუჩა", StringComparison.Ordinal) == true);
        var cadastral = rows.Select(row => Cadastral().Match(sheet.Words('I', row) ?? "")).FirstOrDefault(m => m.Success);
        var isOurs = rows.Any(row => sheet.Words('G', row) == CompanyInWorkbook);
        return new ImportedProject
        {
            Name = address?.Replace(" ქუჩა", "", StringComparison.Ordinal),
            Address = address,
            CadastralCode = cadastral?.Value,
            Company = isOurs ? Company : null,
            TaxId = isOurs ? CompanyTaxId : null,
        };
    }

    [GeneratedRegex(@"ბინა\s*N?(\d+)")]
    private static partial Regex Apartment();

    [GeneratedRegex(@"\d{2}(\.\d{2,3}){2,5}")]
    private static partial Regex Cadastral();
}
