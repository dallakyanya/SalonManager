using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonManager.Models.Entities;

namespace SalonManager.Data.Configurations;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> e)
    {
        e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        e.Property(x => x.Phone).HasMaxLength(12);
        e.Property(x => x.Position).HasMaxLength(60);
        e.Property(x => x.Login).HasMaxLength(40);
        e.HasIndex(x => x.Login).IsUnique();
        e.ToTable(t => t.HasCheckConstraint("CK_Employees_Commission", "CommissionPercent BETWEEN 0 AND 100"));

        // связь «многие ко многим»: какие услуги выполняет мастер
        e.HasMany(x => x.Services).WithMany(s => s.Masters)
            .UsingEntity(j => j.ToTable("EmployeeServices"));
    }
}

public class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> e)
    {
        e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        e.Property(x => x.Phone).HasMaxLength(12).IsRequired();
        e.Property(x => x.Email).HasMaxLength(100);
        e.Property(x => x.Notes).HasMaxLength(500);
        e.HasIndex(x => x.Phone).IsUnique();
        e.ToTable(t => t.HasCheckConstraint("CK_Clients_Discount", "DiscountPercent BETWEEN 0 AND 100"));
    }
}
