using AppointmentUpdate.Core.Entities;
using AppointmentUpdate.Infrastructure.Configurations;
using Microsoft.EntityFrameworkCore;

namespace AppointmentUpdate.Infrastructure.Persistence;

public sealed class AppointmentDbContext : DbContext
{
    public AppointmentDbContext(DbContextOptions<AppointmentDbContext> options)
        : base(options)
    {
    }

    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("Scheduling");
        modelBuilder.ApplyConfiguration(new AppointmentConfiguration());
    }
}
