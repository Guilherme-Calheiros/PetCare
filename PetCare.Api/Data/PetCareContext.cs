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
    }
}