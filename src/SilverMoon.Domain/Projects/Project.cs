using SilverMoon.Domain.Activity;
using SilverMoon.Domain.Common;

namespace SilverMoon.Domain.Projects;

/// <summary>One building with its own apartments, sales, expenses and money.</summary>
public class Project : TrackedRecord
{
    public const int MaxNameLength = 120;
    public const int MaxTextLength = 200;
    public const decimal DefaultUsdRate = 2.70m;

    private Project()
    {
    }

    public Project(
        Guid id, string name, string? address, string? cadastralCode, string? company, string? taxId, decimal usdRate, decimal? bankTarget)
        : base(id, id)
    {
        Edit(name, address, cadastralCode, company, taxId, usdRate, bankTarget);
    }

    public string Name { get; private set; } = null!;

    public string? Address { get; private set; }

    public string? CadastralCode { get; private set; }

    public string? Company { get; private set; }

    public string? TaxId { get; private set; }

    /// <summary>Lari per one dollar, used only while no rate of the National Bank is known.</summary>
    public decimal UsdRate { get; private set; }

    /// <summary>The amount in dollars the sales have to bring to the bank; null when nobody follows it.</summary>
    public decimal? BankTarget { get; private set; }

    public override RecordType RecordType => RecordType.Project;

    public override string Title => Name;

    public void Edit(
        string name, string? address, string? cadastralCode, string? company, string? taxId, decimal usdRate, decimal? bankTarget)
    {
        Name = name.Trim();
        Address = Text.OrNull(address);
        CadastralCode = Text.OrNull(cadastralCode);
        Company = Text.OrNull(company);
        TaxId = Text.OrNull(taxId);
        UsdRate = usdRate;
        BankTarget = bankTarget;
    }
}
