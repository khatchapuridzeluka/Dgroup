using SilverMoon.Domain.Expenses;
using SilverMoon.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.ConfigureRecord("expenses");
        builder.Property(e => e.Name).HasMaxLength(Expense.MaxNameLength);
        builder.Property(e => e.Supplier).HasMaxLength(Expense.MaxSupplierLength);
        builder.Property(e => e.Amount).IsMoney();
        builder.Property(e => e.Currency).IsName();
        builder.Property(e => e.Method).IsName();
        builder.Property(e => e.PaidBy).HasMaxLength(Expense.MaxPaidByLength);
        builder.Property(e => e.Note).HasMaxLength(Expense.MaxNoteLength);
        builder.Property(e => e.Source).HasMaxLength(Expense.MaxSourceLength);
        builder.HasOne<Project>().WithMany().HasForeignKey(e => e.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ExpenseCategory>().WithMany().HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.ProjectId, e.IsDeleted, e.Date });
        builder.HasIndex(e => new { e.ProjectId, e.Name });
    }
}
