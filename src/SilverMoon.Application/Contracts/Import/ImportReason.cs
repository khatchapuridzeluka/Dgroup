namespace SilverMoon.Application.Contracts;

/// <summary>Why a total here is not the workbook's.</summary>
public enum ImportReason
{
    /// <summary>The workbook's formula starts too low or ends too high and leaves rows out.</summary>
    FormulaMissesRows,

    /// <summary>Money received from buyers was written among the expenses.</summary>
    BuyerPayments,

    /// <summary>A buyer's payment for the utilities was written among the expenses.</summary>
    BuyerUtilities,

    /// <summary>An amount without a name, so it belongs to nobody.</summary>
    WithoutName,
}
