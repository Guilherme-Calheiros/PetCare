
namespace PetCare.Api.Contracts.Auth;

public record RegisterRequest(
    string Name,
    string Email,
    string Password
);
