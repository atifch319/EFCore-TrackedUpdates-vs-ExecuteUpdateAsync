using AppointmentUpdate.Core.Entities;
using AppointmentUpdate.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AppointmentUpdate.Infrastructure.Configurations;

public sealed class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        builder.ToTable("Appointments", "Scheduling");
        builder.HasKey(x => x.AppointmentId);

        builder.Property(x => x.AppointmentId)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.ClinicId).IsRequired();
        builder.Property(x => x.PatientId).IsRequired();
        builder.Property(x => x.ProviderId).IsRequired();

        builder.Property(x => x.AppointmentDate)
            .HasColumnType("datetime2")
            .IsRequired()
            .HasConversion(
                value => DateTime.SpecifyKind(value, DateTimeKind.Utc),
                value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        builder.Property(x => x.AppointmentStatus)
            .HasConversion<int>()
            .IsRequired();

        builder.Property(x => x.AppointmentTypeId).IsRequired();

        builder.Property(x => x.VisitReason)
            .HasMaxLength(250)
            .HasColumnType("nvarchar(250)");

        builder.Property(x => x.Notes)
            .HasMaxLength(1000)
            .HasColumnType("nvarchar(1000)");

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnType("datetime2")
            .IsRequired()
            .HasConversion(
                value => DateTime.SpecifyKind(value, DateTimeKind.Utc),
                value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        builder.Property(x => x.UpdatedAtUtc)
            .HasColumnType("datetime2")
            .HasConversion(
                value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value,
                value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);

        builder.Property(x => x.RowVersion)
            .IsRowVersion()
            .IsConcurrencyToken()
            .IsRequired();

        builder.Property(x => x.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasIndex(x => new { x.ClinicId, x.AppointmentStatus, x.AppointmentDate })
            .HasDatabaseName("IX_Appointments_ClinicId_AppointmentStatus_AppointmentDate");

        builder.HasQueryFilter("SoftDeletionFilter", x => !x.IsDeleted);
    }
}
