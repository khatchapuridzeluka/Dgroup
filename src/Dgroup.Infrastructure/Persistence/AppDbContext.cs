using Dgroup.Domain.Activity;
using Dgroup.Domain.Budget;
using Dgroup.Domain.Calculations;
using Dgroup.Domain.Chat;
using Dgroup.Domain.Common;
using Dgroup.Domain.Expenses;
using Dgroup.Domain.Funding;
using Dgroup.Domain.Projects;
using Dgroup.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace Dgroup.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Deal> Deals => Set<Deal>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<FundingSource> FundingSources => Set<FundingSource>();
    public DbSet<FundingEntry> FundingEntries => Set<FundingEntry>();
    public DbSet<BudgetItem> BudgetItems => Set<BudgetItem>();
    public DbSet<Calculation> Calculations => Set<Calculation>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
    public DbSet<ChatConversation> ChatConversations => Set<ChatConversation>();
    public DbSet<ModelCall> ModelCalls => Set<ModelCall>();
    public DbSet<ActivityEntry> Activity => Set<ActivityEntry>();

    /// <summary>True while a whole workbook is saved: the history then gets one line for the import instead of one per record.</summary>
    public bool IsImporting { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        HideDeleted<Project>(modelBuilder);
        HideDeleted<Unit>(modelBuilder);
        HideDeleted<Deal>(modelBuilder);
        HideDeleted<Payment>(modelBuilder);
        HideDeleted<Expense>(modelBuilder);
        HideDeleted<ExpenseCategory>(modelBuilder);
        HideDeleted<FundingSource>(modelBuilder);
        HideDeleted<FundingEntry>(modelBuilder);
        HideDeleted<BudgetItem>(modelBuilder);
        HideDeleted<Calculation>(modelBuilder);
    }

    private static void HideDeleted<TRecord>(ModelBuilder modelBuilder)
        where TRecord : TrackedRecord
    {
        modelBuilder.Entity<TRecord>().HasQueryFilter(r => !r.IsDeleted);
    }
}
