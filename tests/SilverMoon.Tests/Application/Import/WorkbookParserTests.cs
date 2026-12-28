using SilverMoon.Application.Contracts;
using SilverMoon.Application.Exceptions;
using SilverMoon.Application.Import;
using SilverMoon.Application.Models;
using SilverMoon.Domain.Common;
using SilverMoon.Domain.Expenses;
using SilverMoon.Domain.Funding;
using SilverMoon.Domain.Sales;

namespace SilverMoon.Tests.Application.Import;

public class WorkbookParserTests
{
    private readonly ImportedWorkbook _workbook = WorkbookParser.Parse(SampleWorkbook.Create());

    [Fact]
    public void Project_IsReadFromTheSalesSheet()
    {
        var project = _workbook.Project;

        Assert.Equal(("მესხის 19", "მესხის ქუჩა 19", "03.01.23.084"), (project.Name, project.Address, project.CadastralCode));
        Assert.Equal(("შპს დ. გრუპი", "405730847"), (project.Company, project.TaxId));
        Assert.Equal(100_000, project.BankTarget);
    }

    [Fact]
    public void Expenses_HaveTheirDateCurrencyAndCategory()
    {
        var rebar = Expense("არმატურა");

        Assert.Equal((new DateOnly(2026, 1, 14), 5_000m, Currency.GEL, true), (rebar.Date, rebar.Amount, rebar.Currency, rebar.IsConstruction));
        Assert.Equal((DefaultCategories.Rebar, "28ტ", "ანგარიში!6"), (rebar.Category, rebar.Supplier, rebar.Source));
        Assert.Equal((4_000m, Currency.USD, true), (Expense("ვიტრაჟები").Amount, Expense("ვიტრაჟები").Currency, Expense("ვიტრაჟები").IsConstruction));
        Assert.Equal((15_000m, Currency.USD, false), (Expense("თორნიკეს").Amount, Expense("თორნიკეს").Currency, Expense("თორნიკეს").IsConstruction));
    }

    [Fact]
    public void APaymentAfterAnEmptyCell_IsRead_AndTheTableBesideIsNot()
    {
        var deal = _workbook.Units.Single(u => u is { Type: UnitType.Apartment, Number: 3 }).Deal!;

        Assert.Equal([9_000m, 185m], deal.Payments.Select(p => p.Amount));
        Assert.StartsWith("განშლა2!M13", deal.Payments[1].Source);
    }

    [Fact]
    public void ARowAboveTheFirstDate_GetsThatDate()
    {
        Assert.Equal(new DateOnly(2026, 1, 14), Expense("პროექტი").Date);
        Assert.Equal("14.01.2026", Note(ImportNoteKind.DateMissing).After);
    }

    [Fact]
    public void AnImpossibleDate_IsReadFromTheDatesAroundIt()
    {
        var note = Note(ImportNoteKind.DateRepaired);

        Assert.Equal(new DateOnly(2026, 1, 29), Expense("მანქანა").Date);
        Assert.Equal(("ანგარიში!A10", "29.02.2026", "29.01.2026"), (note.Cell, note.Before, note.After));
    }

    [Fact]
    public void AnAmountWrittenOneRowTooHigh_GoesToItsRow()
    {
        Assert.Equal(140, Expense("ხელფასი").Amount);
        Assert.Equal((3_000m, false), (Expense("საპენსიო").Amount, Expense("საპენსიო").IsConstruction));
        Assert.Equal(DefaultCategories.Taxes, Expense("საპენსიო").Category);
        Assert.Equal("საპენსიო", Note(ImportNoteKind.AmountMoved).After);
    }

    [Fact]
    public void ARowWithoutAnAmount_IsKept()
    {
        Assert.Equal(0, Expense("ფიცარი").Amount);
        Assert.Equal("ანგარიში!C11", Note(ImportNoteKind.AmountMissing).Cell);
    }

    [Fact]
    public void WhoPaid_IsReadFromTheRemark()
    {
        Assert.Equal("თორნიკე", Expense("წებოცემენტი").PaidBy);
    }

    [Fact]
    public void MoneyFromBuyers_GivesThePaymentsTheirDates_AndIsNoExpense()
    {
        Assert.Equal([(1_000m, new DateOnly(2026, 2, 16)), (39_000m, (DateOnly?)null)], Payments(1));
        Assert.Equal([(9_000m, new DateOnly(2026, 2, 20)), (185m, new DateOnly(2026, 2, 20))], Payments(3));
        Assert.DoesNotContain(_workbook.Expenses, e => e.Name.Contains("სართული") || e.Name is "კომერციული" or "ბერიძემ");
    }

    [Fact]
    public void Units_HaveFloorsFromTheRepeatingAreas()
    {
        Assert.Equal([(1, 2), (2, 2), (3, 3), (4, 3), (5, 4)],
            _workbook.Units.Where(u => u.Type == UnitType.Apartment).Select(u => (u.Number, u.Floor!.Value)));
    }

    [Fact]
    public void ABuyerWithoutAPrice_IsABarter_AndTheAreaComesFromTheOtherSheet()
    {
        var unit = Unit(UnitType.Apartment, 4);

        Assert.Equal((DealKind.Barter, "თორნიკე", 65.7m), (unit.Deal!.Kind, unit.Deal.BuyerName, unit.Area!.Value));
    }

    [Fact]
    public void TheFullerName_IsUsed_AndADifferentPersonIsReported()
    {
        Assert.Equal("ანა ბერიძე", Unit(UnitType.Apartment, 1).Deal!.BuyerName);
        Assert.Equal("გიგა მელაძე", Unit(UnitType.Apartment, 5).Deal!.BuyerName);
        Assert.Equal("თეიმურაზ ლომიძე", Unit(UnitType.Commercial, 1).Deal!.BuyerName);
        Assert.Equal("ლევან ბერიძე", Unit(UnitType.Apartment, 3).Deal!.BuyerName);
        Assert.Equal(("ლევან ბერიძე", "ნინო კაპანაძე"), (Note(ImportNoteKind.BuyerDiffers).Before, Note(ImportNoteKind.BuyerDiffers).After));
    }

    [Fact]
    public void CommercialSpaceAndParking_AreUnitsToo()
    {
        Assert.Equal((100m, 80_000m), (Unit(UnitType.Commercial, 2).Area!.Value, Unit(UnitType.Commercial, 2).Price!.Value));
        Assert.Equal(4, _workbook.Units.Count(u => u.Type == UnitType.Parking && u.Price == 2_000));
        Assert.Equal((DealKind.Reservation, "გიგა", "ბინა N5"),
            (Unit(UnitType.Parking, 1).Deal!.Kind, Unit(UnitType.Parking, 1).Deal!.BuyerName, Unit(UnitType.Parking, 1).Deal!.Note));
    }

    [Fact]
    public void Accounting_IsReadForEveryDeal()
    {
        var first = Unit(UnitType.Apartment, 1).Deal!;
        var owing = Unit(UnitType.Apartment, 5).Deal!;
        var mortgage = Unit(UnitType.Apartment, 3).Deal!;

        Assert.Equal((3_150m, true, 21_585m, "აპრილი", 2_610m),
            (first.UtilityFee!.Value, first.IsUtilityFeePaid, first.VatPaid!.Value, first.VatPeriod, first.VatPending!.Value));
        Assert.Equal((3_150m, false), (owing.UtilityFee!.Value, owing.IsUtilityFeePaid));
        Assert.Equal((true, true, 39_286m), (mortgage.IsMortgage, mortgage.IsRegistered, mortgage.BankPlanned!.Value));
        Assert.Equal(30_000, first.BankAmount);
        Assert.Equal("598 11 12 22", first.Phone);
    }

    [Fact]
    public void PartnersAndTheBank_HaveTheirEntries()
    {
        var datuchi = _workbook.Funding.Single(f => f.Name == "დათუჩი");
        var bank = _workbook.Funding.Single(f => f.Kind == FundingKind.Bank);

        Assert.Equal([(FundingEntryType.Contribution, 50_000m), (FundingEntryType.Return, 50_000m), (FundingEntryType.Interest, 500m)],
            datuchi.Entries.Select(e => (e.Type, e.Amount)));
        Assert.Equal("კრედო", bank.Entries.Single(e => e.Type == FundingEntryType.Interest).Note);
        Assert.Equal(["არქიტექტორი", "დღგ"], _workbook.Budget.Select(b => b.Name));
    }

    [Fact]
    public void SmallSums_BecomeCalculations()
    {
        Assert.Equal([("კომუნალური თანხა", 6_700m), ("აივანი", 260m), ("ვალის მოკლება", 160m)],
            _workbook.Calculations.Select(c => (c.Name, c.Lines.Sum(l => l.Amount))));
    }

    [Fact]
    public void EveryTotalOfTheWorkbook_IsReachedOrExplained()
    {
        Assert.All(_workbook.Checks, check => Assert.True(check.IsExplained, $"{check.Kind}: {check.Workbook} and {check.Imported}"));
        Assert.Equal(Enum.GetValues<ImportCheckKind>().Except([ImportCheckKind.CommercialSales, ImportCheckKind.CommercialPaid]),
            _workbook.Checks.Select(c => c.Kind).Order());
        var other = _workbook.Checks.Single(c => c.Kind == ImportCheckKind.OtherUsd);
        Assert.Equal((45_000m, 15_000m), (other.Workbook, other.Imported));
        Assert.Equal((ImportReason.BuyerPayments, -30_000m), (other.Differences.Single().Reason, other.Differences.Single().Amount));
        var bank = _workbook.Checks.Single(c => c.Kind == ImportCheckKind.Bank);
        Assert.Equal((ImportReason.WithoutName, -260m), (bank.Differences.Single().Reason, bank.Differences.Single().Amount));
    }

    [Fact]
    public void AWorkbookWithOtherSheets_IsRefused()
    {
        var other = new Workbook { Sheets = [new SheetBuilder("Sheet1").Row(1, "სახელი", "თანხა").Row(2, "ა", 1).Build()] };

        var refused = Assert.Throws<InvalidRequestException>(() => WorkbookParser.Parse(other));

        Assert.Equal(ErrorCode.WorkbookUnknown, refused.Code);
    }

    private ImportedExpense Expense(string name)
    {
        return Assert.Single(_workbook.Expenses, e => e.Name == name);
    }

    private ImportNote Note(ImportNoteKind kind)
    {
        return Assert.Single(_workbook.Notes, n => n.Kind == kind);
    }

    private ImportedUnit Unit(UnitType type, int number)
    {
        return Assert.Single(_workbook.Units, u => u.Type == type && u.Number == number);
    }

    private IEnumerable<(decimal, DateOnly?)> Payments(int apartment)
    {
        return Unit(UnitType.Apartment, apartment).Deal!.Payments.Select(p => (p.Amount, p.Date));
    }
}
