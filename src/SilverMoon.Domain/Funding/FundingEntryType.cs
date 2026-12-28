namespace SilverMoon.Domain.Funding;

public enum FundingEntryType
{
    /// <summary>Money put into the project: a partner's contribution or a loan.</summary>
    Contribution,

    /// <summary>Money returned from the contribution or the loan.</summary>
    Return,

    /// <summary>Interest paid on it; it does not lower what is owed.</summary>
    Interest,
}
