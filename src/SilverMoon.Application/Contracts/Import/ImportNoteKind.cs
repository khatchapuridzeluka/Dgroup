namespace SilverMoon.Application.Contracts;

public enum ImportNoteKind
{
    /// <summary>A date that is impossible or out of order was read as the one it must have been.</summary>
    DateRepaired,

    /// <summary>Rows above the first date got that date.</summary>
    DateMissing,

    /// <summary>So many rows share one date that the dates in between were probably not written.</summary>
    DateRepeated,

    /// <summary>The same thing was spelled differently.</summary>
    SpellingFixed,

    /// <summary>An amount was written one row too high.</summary>
    AmountMoved,

    /// <summary>A row with two amounts became two expenses.</summary>
    AmountSplit,

    /// <summary>A row without an amount, kept so that nothing is lost.</summary>
    AmountMissing,

    /// <summary>Money from a buyer among the expenses: it is the date of that buyer's payment, not an expense.</summary>
    BuyerPayment,

    /// <summary>Money from a buyer among the expenses that fits no payment in the sales sheet.</summary>
    BuyerPaymentNotFound,

    /// <summary>A buyer paid for the utilities; it is not an expense.</summary>
    BuyerUtility,

    /// <summary>A row that only says that something was sold or brought.</summary>
    SaleRemark,

    /// <summary>Two sheets name different buyers for the same unit.</summary>
    BuyerDiffers,

    /// <summary>An amount in the bank list without a name.</summary>
    BankAmountWithoutName,

    /// <summary>Payments whose date is nowhere in the workbook.</summary>
    PaymentsWithoutDate,
}
