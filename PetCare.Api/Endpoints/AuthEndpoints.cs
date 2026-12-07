
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using PetCare.Api.Contracts.Auth;
using PetCare.Api.Models;

namespace PetCare.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/auth")
            .WithTags("Auth");

        auth.MapPost("/register", async (
            [FromBody] RegisterRequest request,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name) ||
                string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return Results.BadRequest(new
                {
                    message = "Preencha todos os campos."
                });
            }

            var user = new ApplicationUser
            {
                Name = request.Name.Trim(),
                Email = request.Email.Trim(),
                UserName = request.Email.Trim()
            };

            var result = await userManager.CreateAsync(
                user,
                request.Password
            );

            if (!result.Succeeded)
            {
                return Results.ValidationProblem(
                    result.Errors
                        .GroupBy(error => error.Code)
                        .ToDictionary(
                            group => group.Key,
                            group => group.Select(error => error.Description).ToArray()
                        )
                );
            }

            var roleResult = await userManager.AddToRoleAsync(user, "Customer");

            if (!roleResult.Succeeded)
            {
                await userManager.DeleteAsync(user);

                return Results.Problem(
                    "Não foi possível configurar as permissões do usuário."
                );
            }

            await signInManager.SignInAsync(user, isPersistent: true);

            var response = new AuthResponse(
                user.Id,
                user.Name,
                user.Email!
            );

            return Results.Created("/auth/me", response);
        });

        auth.MapPost("/login", async (
            [FromBody] LoginRequest request,
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return Results.BadRequest(new
                {
                    message = "Informe email e senha."
                });
            }

            var user = await userManager.FindByEmailAsync(request.Email);

            if (user is null)
                return Results.Unauthorized();

            var result = await signInManager.PasswordSignInAsync(
                user,
                request.Password,
                isPersistent: true,
                lockoutOnFailure: true
            );

            if (!result.Succeeded)
                return Results.Unauthorized();

            var response = new AuthResponse(
                user.Id,
                user.Name,
                user.Email!
            );

            return Results.Ok(response);
        });

        auth.MapPost("/logout", async (
            SignInManager<ApplicationUser> signInManager) =>
        {
            await signInManager.SignOutAsync();

            return Results.NoContent();
        })
        .RequireAuthorization();

        auth.MapGet("/me", async (
            HttpContext httpContext,
            UserManager<ApplicationUser> userManager) =>
        {
            var user = await userManager.GetUserAsync(
                httpContext.User
            );

            if (user is null)
                return Results.Unauthorized();

            return Results.Ok(new AuthResponse(
                user.Id,
                user.Name,
                user.Email!
            ));
        })
        .RequireAuthorization();
    }
}
