using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace PetCare.Api.Data;

public class PetCareContext : IdentityDbContext<IdentityUser>
{
    public PetCareContext(DbContextOptions<PetCareContext> options)
        : base(options)
    {
    }
}