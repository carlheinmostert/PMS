using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence.Configurations;

public class KeyResultConfiguration : IEntityTypeConfiguration<KeyResult>
{
    public void Configure(EntityTypeBuilder<KeyResult> builder)
    {
        builder.HasKey(kr => kr.Id);
        builder.Property(kr => kr.Title).HasMaxLength(300).IsRequired();
        builder.Property(kr => kr.TargetValue).HasPrecision(18, 2);
        builder.Property(kr => kr.CurrentValue).HasPrecision(18, 2);

        builder.HasOne(kr => kr.Goal)
            .WithMany(g => g.KeyResults)
            .HasForeignKey(kr => kr.GoalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Ignore(kr => kr.ProgressPercentage);
    }
}
