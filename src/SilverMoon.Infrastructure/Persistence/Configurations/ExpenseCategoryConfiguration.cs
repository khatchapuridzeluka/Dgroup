using SilverMoon.Domain.Expenses;
using SilverMoon.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class ExpenseCategoryConfiguration : IEntityTypeConfiguration<ExpenseCategory>
{
    public void Configure(EntityTypeBuilder<ExpenseCategory> builder)
    {
        builder.ConfigureRecord("expense_categories");
        builder.Property(c => c.Name).HasMaxLength(ExpenseCategory.MaxNameLength);
        builder.Property(c => c.Color).HasMaxLength(ExpenseCategory.MaxColorLength);
        builder.Property(c => c.Key).HasMaxLength(ExpenseCategory.MaxKeyLength);
        builder.Property(c => c.Kind).IsName();
        builder.HasOne<Project>().WithMany().HasForeignKey(c => c.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(c => new { c.ProjectId, c.IsDeleted, c.Position });
    }
}
