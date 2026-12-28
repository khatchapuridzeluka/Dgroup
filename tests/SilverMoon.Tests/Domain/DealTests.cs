using SilverMoon.Domain.Sales;

namespace SilverMoon.Tests.Domain;

public class DealTests
{
    [Fact]
    public void Paid_AndRemaining_ComeFromThePayments()
    {
        var deal = Sale(40_000, 1_000, 9_000);

        Assert.Equal(10_000, deal.Paid);
        Assert.Equal(30_000, deal.Remaining);
        Assert.False(deal.IsPaid);
    }

    [Fact]
    public void ADeletedPayment_DoesNotCount_UntilItIsBroughtBack()
    {
        var deal = Sale(40_000, 1_000, 9_000);

        deal.Payments[1].Delete();
        Assert.Equal(1_000, deal.Paid);

        deal.Payments[1].Restore();
        Assert.Equal(10_000, deal.Paid);
    }

    [Theory]
    [InlineData(39_994, false)]
    [InlineData(39_995, true)]
    [InlineData(40_000, true)]
    [InlineData(41_000, true)]
    public void IsPaid_AllowsARoundingDifference(decimal paid, bool expected)
    {
        Assert.Equal(expected, Sale(40_000, paid).IsPaid);
    }

    [Fact]
    public void Remaining_IsNeverNegative()
    {
        Assert.Equal(0, Sale(40_000, 41_000).Remaining);
    }

    [Fact]
    public void ADealWithoutAPrice_IsNotCalledPaid()
    {
        Assert.False(Sale(0).IsPaid);
    }

    [Fact]
    public void AUtilityFee_CannotBePaid_WhenThereIsNone()
    {
        var deal = Sale(40_000);

        deal.SetAccounting(null, null, utilityFee: null, isUtilityFeePaid: true, null, null, null);

        Assert.False(deal.IsUtilityFeePaid);
    }

    private static Deal Sale(decimal price, params decimal[] payments)
    {
        var project = Guid.CreateVersion7();
        var deal = new Deal(Guid.CreateVersion7(), project, Guid.CreateVersion7(), DealKind.Sale, "მარინა", null, price, null, false, false, null);
        foreach (var amount in payments)
        {
            deal.AddPayment(new Payment(Guid.CreateVersion7(), project, deal.Id, amount, null, null, null));
        }

        return deal;
    }
}
