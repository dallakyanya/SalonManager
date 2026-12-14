using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonManager.Models.Entities;

namespace SalonManager.Data.Configurations;

public class ServiceCategoryConfiguration : IEntityTypeConfiguration<ServiceCategory>
{
    public void Configure(EntityTypeBuilder<ServiceCategory> e)
    {
        e.Property(x => x.Name).HasMaxLength(80).IsRequired();
        e.HasIndex(x => x.Name).IsUnique();
    }
}

public class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> e)
    {
        e.Property(x => x.Name).HasMaxLength(120).IsRequired();
        e.HasOne(x => x.Category).WithMany(c => c.Services).HasForeignKey(x => x.CategoryId);
        e.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Services_Price", "Price > 0");
            t.HasCheckConstraint("CK_Services_Duration", "DurationMinutes > 0 AND DurationMinutes % 15 = 0");
        });
    }
}
