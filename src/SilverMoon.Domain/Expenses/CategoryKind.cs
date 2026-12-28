namespace SilverMoon.Domain.Expenses;

public enum CategoryKind
{
    /// <summary>What the building costs.</summary>
    Cost,

    /// <summary>Interest and money returned to partners and lenders: it leaves the cash box, but the building does not cost more.</summary>
    Financing,
}
