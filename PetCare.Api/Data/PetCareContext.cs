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
    }
}