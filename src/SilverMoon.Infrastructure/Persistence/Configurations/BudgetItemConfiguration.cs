using SilverMoon.Domain.Budget;
using SilverMoon.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class BudgetItemConfiguration : IEntityTypeConfiguration<BudgetItem>
{
    public void Configure(EntityTypeBuilder<BudgetItem> builder)
    {
        builder.ConfigureRecord("budget_items");
        builder.Property(b => b.Name).HasMaxLength(BudgetItem.MaxNameLength);
        builder.Property(b => b.Amount).IsMoney();
        builder.Property(b => b.Currency).IsName();
        builder.Property(b => b.Status).IsName();
        builder.Property(b => b.Match).HasMaxLength(BudgetItem.MaxMatchLength);
        builder.Property(b => b.Note).HasMaxLength(BudgetItem.MaxNoteLength);
        builder.HasOne<Project>().WithMany().HasForeignKey(b => b.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(b => new { b.ProjectId, b.IsDeleted, b.Position });
    }
}
