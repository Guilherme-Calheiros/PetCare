using Microsoft.AspNetCore.Identity;

namespace PetCare.Api.Models;

public class ApplicationUser : IdentityUser
{
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<Pet> Pets { get; set; } = new List<Pet>();
}