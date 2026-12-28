using SilverMoon.Application.Models;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Application.Import;

internal static class RegisterReader
{
    public static Register Read(WorkbookSheet sheet)
    {
        var units = new Dictionary<(UnitType, int), RegisterRow>();
        var last = 0;
        for (var row = 1; row <= sheet.LastRow; row++)
        {
            UnitType? type = sheet.Words('B', row) switch
            {
                "ბინა" => UnitType.Apartment,
                "კომერციული" => UnitType.Commercial,
                _ => null,
            };
            if (type is null || SheetFinder.Number(sheet.Words('C', row)) is not { } number)
            {
                continue;
            }

            last = row;
            units[(type.Value, number)] = new RegisterRow
            {
                Buyer = sheet.Words('D', row) is { } buyer ? PersonNames.Clean(buyer) : null,
                Area = sheet.Number('E', row) is > 0 and var area ? Money.Round(area) : null,
                IsRegistered = sheet.Words('I', row) == SalesReader.Registered,
                IsMortgage = sheet.Words('J', row) == SalesReader.Mortgage,
                BankPlanned = sheet.Number('K', row) is > 0 and var planned ? Money.Round(planned) : null,
            };
        }

        var sums = Enumerable.Range(last + 1, Math.Max(0, sheet.LastRow - last))
            .Select(row => (Row: row, Value: sheet.Number('K', row)))
            .Where(s => s.Value is not null)
            .ToList();
        var hasTarget = sums.Count == 4 && Money.Round(sums[0].Value!.Value + sums[1].Value!.Value) == Money.Round(sums[2].Value!.Value);

        return new Register
        {
            SheetName = sheet.Name,
            Units = units,
            BankPlanned = sums.Count > 0 ? Money.Round(sums[0].Value!.Value) : null,
            BankPlannedCell = sums.Count > 0 ? sheet.Address('K', sums[0].Row) : null,
            BankTarget = hasTarget ? Money.Round(sums[2].Value!.Value + sums[3].Value!.Value) : null,
        };
    }
}
