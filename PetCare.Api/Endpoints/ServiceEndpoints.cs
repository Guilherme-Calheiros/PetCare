using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetCare.Api.Contracts.Services;
using PetCare.Api.Data;
using PetCare.Api.Models;

namespace PetCare.Api.Endpoints;

public static class ServiceEndpoints
{
    public static void MapServiceEndpoints(this WebApplication app)
    {
        var services = app.MapGroup("/services")
            .WithTags("Services");

        var adminServices = app.MapGroup("/services")
            .WithTags("Services - Admin")
            .RequireAuthorization(policy => policy.RequireRole("Admin"));

        services.MapGet("", async (PetCareContext context) =>
        {
            var result = await context.Services
                .AsNoTracking()
                .Where(service => service.IsActive == true)
                .Select(service => new ServiceResponse(
                    service.Id,
                    service.Name,
                    service.Description,
                    service.IsActive,
                    service.Prices.Select(price => new ServicePriceResponse(
                        price.Id,
                        price.PetSize,
                        price.Price,
                        price.DurationMinutes
                    )).ToList()
                ))
                .ToListAsync();

            return Results.Ok(result);
        });

        services.MapGet("{serviceId:guid}", async (
            [FromRoute] Guid serviceId,
            PetCareContext context) =>
        {
            var service = await context.Services
                .AsNoTracking()
                .Where(service => service.Id == serviceId && service.IsActive)
                .Select(service => new ServiceResponse(
                    service.Id,
                    service.Name,
                    service.Description,
                    service.IsActive,
                    service.Prices.Select(price => new ServicePriceResponse(
                        price.Id,
                        price.PetSize,
                        price.Price,
                        price.DurationMinutes
                    )).ToList()
                ))
                .FirstOrDefaultAsync();

            return service is null
                ? Results.NotFound()
                : Results.Ok(service);
        });

        adminServices.MapPost("", async (
            [FromBody] CreateServiceRequest request,
            PetCareContext context) =>
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                return Results.BadRequest("Informe o nome do serviço.");

            var validation = ValidatePrices(request.Prices);

            if (validation is not null)
                return Results.ValidationProblem(validation);

            var service = new Service
            {
                Name = request.Name.Trim(),
                Description = request.Description?.Trim(),
                Prices = request.Prices.Select(p => new ServicePrice
                {
                    PetSize = p.PetSize,
                    Price = p.Price,
                    DurationMinutes = p.DurationMinutes
                }).ToList()
            };

            context.Services.Add(service);
            await context.SaveChangesAsync();

            return Results.Created(
                $"/services/{service.Id}",
                ToResponse(service)
            );
        });

        adminServices.MapPut("{serviceId:guid}", async (
            [FromRoute] Guid serviceId,
            [FromBody] UpdateServiceRequest request,
            PetCareContext context) =>
        {
            var service = await context.Services
                .Include(s => s.Prices)
                .FirstOrDefaultAsync(s => s.Id == serviceId);

            if (service is null)
                return Results.NotFound();

            if (string.IsNullOrWhiteSpace(request.Name))
                return Results.BadRequest("Informe o nome do serviço.");

            var validation = ValidatePrices(request.Prices);

            if (validation is not null)
                return Results.ValidationProblem(validation);

            service.Name = request.Name.Trim();
            service.Description = request.Description?.Trim();

            context.ServicePrices.RemoveRange(service.Prices);

            service.Prices = request.Prices.Select(p => new ServicePrice
            {
                ServiceId = service.Id,
                PetSize = p.PetSize,
                Price = p.Price,
                DurationMinutes = p.DurationMinutes
            }).ToList();

            await context.SaveChangesAsync();

            return Results.Ok(ToResponse(service));
        });

        adminServices.MapDelete("{serviceId:guid}", async (
            [FromRoute] Guid serviceId,
            PetCareContext context) =>
        {
            var service = await context.Services
                .FirstOrDefaultAsync(s => s.Id == serviceId);

            if (service is null)
                return Results.NotFound();

            service.IsActive = false;

            await context.SaveChangesAsync();

            return Results.NoContent();
        });
    }

    private static ServiceResponse ToResponse(Service service)
    {
        return new ServiceResponse(
            service.Id,
            service.Name,
            service.Description,
            service.IsActive,
            service.Prices.Select(p => new ServicePriceResponse(
                p.Id,
                p.PetSize,
                p.Price,
                p.DurationMinutes
            )).ToList()
        );
    }

    private static Dictionary<string, string[]>? ValidatePrices(
        List<ServicePriceRequest> prices)
    {
        var errors = new Dictionary<string, string[]>();

        if (prices is null || prices.Count == 0)
        {
            errors.Add("Prices", ["Informe pelo menos um preço."]);
            return errors;
        }

        if (prices.Any(p => !Enum.IsDefined(p.PetSize)))
            errors.Add("PetSize", ["Porte inválido."]);

        if (prices.GroupBy(p => p.PetSize).Any(g => g.Count() > 1))
            errors.Add("PetSize", ["Não pode haver preços duplicados para o mesmo porte."]);

        if (prices.Any(p => p.Price <= 0))
            errors.Add("Price", ["O preço deve ser maior que zero."]);

        if (prices.Any(p => p.DurationMinutes <= 0))
            errors.Add("DurationMinutes", ["A duração deve ser maior que zero."]);

        return errors.Count > 0 ? errors : null;
    }
}