using SilverMoon.Domain.Projects;
using SilverMoon.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace SilverMoon.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ConfigureRecord("payments");
        builder.Property(p => p.Amount).IsMoney();
        builder.Property(p => p.Method).IsName();
        builder.Property(p => p.Note).HasMaxLength(Payment.MaxNoteLength);
        builder.Property(p => p.Source).HasMaxLength(Payment.MaxSourceLength);
        builder.HasOne<Project>().WithMany().HasForeignKey(p => p.ProjectId).OnDelete(DeleteBehavior.Restrict);
    }
}
