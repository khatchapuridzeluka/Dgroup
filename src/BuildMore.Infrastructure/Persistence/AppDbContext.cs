using BuildMore.Domain.Activity;
using BuildMore.Domain.Chat;
using BuildMore.Domain.Common;
using BuildMore.Domain.Documents;
using BuildMore.Domain.Expenses;
using BuildMore.Domain.Projects;
using BuildMore.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace BuildMore.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<UnitPlan> UnitPlans => Set<UnitPlan>();
    public DbSet<Deal> Deals => Set<Deal>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseCategory> ExpenseCategories => Set<ExpenseCategory>();
    public DbSet<DocumentGroup> DocumentGroups => Set<DocumentGroup>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
    public DbSet<ChatConversation> ChatConversations => Set<ChatConversation>();
    public DbSet<ExpenseDraft> ExpenseDrafts => Set<ExpenseDraft>();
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
        HideDeleted<DocumentGroup>(modelBuilder);
        HideDeleted<Document>(modelBuilder);
    }

    private static void HideDeleted<TRecord>(ModelBuilder modelBuilder)
        where TRecord : TrackedRecord
    {
        modelBuilder.Entity<TRecord>().HasQueryFilter(r => !r.IsDeleted);
    }
}
