using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PetCare.Api.Models;

namespace PetCare.Api.Data;

public class PetCareContext : IdentityDbContext<ApplicationUser>
{
    public PetCareContext(DbContextOptions<PetCareContext> options)
        : base(options)
    {
    }

    public DbSet<Pet> Pets { get; set; }
    public DbSet<Service> Services { get; set; }
    public DbSet<ServicePrice> ServicePrices { get; set; }
    public DbSet<BusinessHours> BusinessHours { get; set; }
    public DbSet<ScheduleBlock> ScheduleBlocks { get; set; }
    public DbSet<Appointment> Appointments { get; set; }
    public DbSet<Payment> Payments { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Pet>(entity =>
        {
            entity.Property(p => p.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(p => p.Breed)
                .HasMaxLength(100);

            entity.Property(p => p.Weight)
                .HasPrecision(5, 2);

            entity.Property(p => p.Observations)
                .HasMaxLength(500);

            entity.HasOne(pet => pet.Owner)
             .WithMany(user => user.Pets)
             .HasForeignKey(pet => pet.OwnerId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Service>(entity =>
        {
            entity.Property(s => s.Name)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(s => s.Description)
                .HasMaxLength(500);

            entity.HasMany(s => s.Prices)
                .WithOne(p => p.Service)
                .HasForeignKey(p => p.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ServicePrice>(entity =>
        {
            entity.Property(p => p.Price)
                .HasPrecision(10, 2);

            entity.HasIndex(p => new { p.ServiceId, p.PetSize })
                .IsUnique();
        });

        builder.Entity<BusinessHours>(entity =>
        {
            entity.HasIndex(b => b.DayOfWeek)
                .IsUnique();
        });

        builder.Entity<ScheduleBlock>(entity =>
        {
            entity.Property(s => s.StartAt)
                .HasColumnType("timestamp without time zone");

            entity.Property(s => s.EndAt)
                .HasColumnType("timestamp without time zone");

            entity.Property(s => s.Reason)
                .HasMaxLength(300);

            entity.HasIndex(s => new { s.StartAt, s.EndAt });

            entity.HasIndex(s => s.DayOfWeek);
        });

        builder.Entity<Appointment>(entity =>
        {
            entity.Property(a => a.StartAt)
                .HasColumnType("timestamp without time zone");

            entity.Property(a => a.EndAt)
                .HasColumnType("timestamp without time zone");

            entity.Property(a => a.HoldExpiresAt)
                .HasColumnType("timestamp with time zone");

            entity.Property(a => a.Price)
                .HasPrecision(10, 2);

            entity.HasOne(a => a.Customer)
                .WithMany()
                .HasForeignKey(a => a.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Pet)
                .WithMany()
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Service)
                .WithMany()
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(a => new { a.StartAt, a.EndAt });
        });

        builder.Entity<Payment>(entity =>
        {
            entity.Property(p => p.Amount)
                .HasPrecision(10, 2)
                .IsRequired();

            entity.Property(p => p.Currency)
                .HasMaxLength(3)
                .IsRequired();

            entity.Property(p => p.Status)
                .HasConversion<string>()
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(p => p.MercadoPagoOrderId)
                .HasMaxLength(100);

            entity.Property(p => p.CheckoutUrl)
                .HasMaxLength(2048);

            entity.Property(p => p.CreatedAt)
                .HasColumnType("timestamp with time zone");

            entity.Property(p => p.PaidAt)
                .HasColumnType("timestamp with time zone");

            entity.Property(p => p.UpdatedAt)
                .HasColumnType("timestamp with time zone");

            entity.HasOne(p => p.Appointment)
                .WithMany(a => a.Payments)
                .HasForeignKey(p => p.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(p => p.AppointmentId);

            entity.HasIndex(p => p.MercadoPagoOrderId)
                .IsUnique();
        });
    }
}