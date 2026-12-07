
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCare.Api.Contracts.Pets;
using PetCare.Api.Data;
using PetCare.Api.Models;

namespace PetCare.Api.Endpoints;

public static class PetEndpoints
{
    public static void MapPetEndpoints(this WebApplication app)
    {
        var pets = app.MapGroup("/pets")
            .WithTags("Pets")
            .RequireAuthorization();

        pets.MapGet("", async (
            ClaimsPrincipal user,
            PetCareContext context) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId is null)
                return Results.Unauthorized();

            var userPets = await context.Pets
                .AsNoTracking()
                .Where(pet => pet.OwnerId == userId)
                .Select(pet => new PetResponse(
                    pet.Id,
                    pet.Name,
                    pet.Species,
                    pet.Breed,
                    pet.Size,
                    pet.Weight,
                    pet.Observations,
                    pet.CreatedAt
                ))
                .ToListAsync();


            return Results.Ok(userPets);
        });

        pets.MapPost("", async (
            [FromBody] CreatePetRequest request,
            ClaimsPrincipal user,
            PetCareContext context) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId is null)
                return Results.Unauthorized();

            var pet = new Pet
            {
                OwnerId = userId,
                Name = request.Name,
                Species = request.Species,
                Breed = request.Breed,
                Size = request.Size,
                Weight = request.Weight,
                Observations = request.Observations
            };

            context.Pets.Add(pet);
            await context.SaveChangesAsync();

            var response = new PetResponse(
                pet.Id,
                pet.Name,
                pet.Species,
                pet.Breed,
                pet.Size,
                pet.Weight,
                pet.Observations,
                pet.CreatedAt
            );

            return Results.Created($"/pets/{pet.Id}", response);
        });

        pets.MapPut("{petId:guid}", async (
            [FromRoute] Guid petId,
            [FromBody] UpdatePetRequest request,
            ClaimsPrincipal user,
            PetCareContext context) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId is null)
                return Results.Unauthorized();

            var pet = await context.Pets.FirstOrDefaultAsync(pet =>
                pet.Id == petId &&
                pet.OwnerId == userId
            );

            if (pet is null)
                return Results.NotFound();

            pet.Name = request.Name;
            pet.Species = request.Species;
            pet.Breed = request.Breed;
            pet.Size = request.Size;
            pet.Weight = request.Weight;
            pet.Observations = request.Observations;

            await context.SaveChangesAsync();

            return Results.Ok(new PetResponse(
                pet.Id,
                pet.Name,
                pet.Species,
                pet.Breed,
                pet.Size,
                pet.Weight,
                pet.Observations,
                pet.CreatedAt
            ));
        });


        pets.MapDelete("{petId:guid}", async (
            [FromRoute] Guid petId,
            ClaimsPrincipal user,
            PetCareContext context) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId is null)
                return Results.Unauthorized();

            var pet = await context.Pets.FirstOrDefaultAsync(pet =>
                pet.Id == petId &&
                pet.OwnerId == userId
            );

            if (pet is null)
                return Results.NotFound();

            context.Pets.Remove(pet);

            await context.SaveChangesAsync();

            return Results.NoContent();
        });

    }
}