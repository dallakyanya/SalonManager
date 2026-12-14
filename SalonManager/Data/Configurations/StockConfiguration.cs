using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonManager.Models.Entities;

namespace SalonManager.Data.Configurations;

public class MaterialConfiguration : IEntityTypeConfiguration<Material>
{
    public void Configure(EntityTypeBuilder<Material> e)
    {
        e.Property(x => x.Name).HasMaxLength(120).IsRequired();
        e.Property(x => x.Unit).HasMaxLength(10).IsRequired();
        e.HasIndex(x => x.Name).IsUnique();
        e.ToTable(t => t.HasCheckConstraint("CK_Materials_Quantity", "Quantity >= 0"));
    }
}

public class MaterialMovementConfiguration : IEntityTypeConfiguration<MaterialMovement>
{
    public void Configure(EntityTypeBuilder<MaterialMovement> e)
    {
        e.Property(x => x.Comment).HasMaxLength(300);
        e.HasOne(x => x.Material).WithMany(m => m.Movements).HasForeignKey(x => x.MaterialId);
        e.HasOne(x => x.Employee).WithMany().HasForeignKey(x => x.EmployeeId);
    }
}

public class SettingConfiguration : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> e)
    {
        e.HasKey(x => x.Key);
        e.Property(x => x.Key).HasMaxLength(50);
    }
}
