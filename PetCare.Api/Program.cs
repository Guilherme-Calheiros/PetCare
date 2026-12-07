using Microsoft.EntityFrameworkCore;
using PetCare.Api.Data;
using Microsoft.AspNetCore.Identity;
using PetCare.Api.Models;
using PetCare.Api.Endpoints;
using System.Text.Json.Serialization;
using PetCare.Api.Services;
using PetCare.Api.Configurations;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(
        new JsonStringEnumConverter()
    );
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<PetCareContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<PetCareContext>()
    .AddDefaultTokenProviders();

builder.Services.AddAuthorization();

builder.Services.AddHostedService<AppointmentExpirationService>();

builder.Services.AddHttpClient<MercadoPagoService>();

builder.Services.AddScoped<WebhookService>();

builder.Services
    .AddOptions<MercadoPagoOptions>()
    .BindConfiguration("MercadoPago")
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.AccessToken),
        "O Access Token do Mercado Pago não foi configurado."
    )
    .Validate(
        options => !string.IsNullOrWhiteSpace(options.WebhookSecret),
        "O Webhook Secret do Mercado Pago não foi configurado."
    )
    .ValidateOnStart();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapPetEndpoints();
app.MapAuthEndpoints();
app.MapServiceEndpoints();
app.MapBusinessHoursEndpoints();
app.MapScheduleBlockEndpoints();
app.MapAvailabilityEndpoints();
app.MapAppointmentEndpoints();
app.MapPaymentEndpoint();
app.MapWebhookEndpoints();

app.Run();
