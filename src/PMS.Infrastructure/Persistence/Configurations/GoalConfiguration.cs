using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence.Configurations;

public class GoalConfiguration : IEntityTypeConfiguration<Goal>
{
    public void Configure(EntityTypeBuilder<Goal> builder)
    {
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Title).HasMaxLength(300).IsRequired();
        builder.HasIndex(g => g.EmployeeId);
        builder.HasIndex(g => g.Status);

        builder.HasOne(g => g.Employee)
            .WithMany(e => e.Goals)
            .HasForeignKey(g => g.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(g => g.CalculatedProgress);
    }
}
