using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalonManager.Models.Entities;

namespace SalonManager.Data.Configurations;

public class WorkShiftConfiguration : IEntityTypeConfiguration<WorkShift>
{
    public void Configure(EntityTypeBuilder<WorkShift> e)
    {
        e.HasOne(x => x.Employee).WithMany(m => m.Shifts).HasForeignKey(x => x.EmployeeId);
        // у мастера не больше одной смены в день
        e.HasIndex(x => new { x.EmployeeId, x.Date }).IsUnique();
    }
}

public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> e)
    {
        e.Property(x => x.Comment).HasMaxLength(500);
        e.HasOne(x => x.Client).WithMany(c => c.Appointments).HasForeignKey(x => x.ClientId);
        e.HasOne(x => x.Employee).WithMany(m => m.Appointments).HasForeignKey(x => x.EmployeeId);
        e.HasOne(x => x.Service).WithMany().HasForeignKey(x => x.ServiceId);

        // по этому индексу быстро ищутся записи мастера на день
        e.HasIndex(x => new { x.EmployeeId, x.StartTime });
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> e)
    {
        // одна оплата на запись
        e.HasOne(x => x.Appointment).WithOne(a => a.Payment).HasForeignKey<Payment>(x => x.AppointmentId);
        e.ToTable(t => t.HasCheckConstraint("CK_Payments_Amount", "Amount >= 0"));
    }
}
