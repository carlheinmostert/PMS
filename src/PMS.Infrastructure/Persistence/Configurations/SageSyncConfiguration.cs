using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PMS.Domain.Entities;

namespace PMS.Infrastructure.Persistence.Configurations;

public class SageSyncConfiguration : IEntityTypeConfiguration<SageSync>
{
    public void Configure(EntityTypeBuilder<SageSync> builder)
    {
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
    }
}
