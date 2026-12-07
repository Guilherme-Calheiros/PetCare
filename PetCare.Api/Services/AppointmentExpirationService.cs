using Microsoft.EntityFrameworkCore;
using PetCare.Api.Data;
using PetCare.Api.Enums;

namespace PetCare.Api.Services;

public class AppointmentExpirationService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AppointmentExpirationService> _logger;

    public AppointmentExpirationService(
        IServiceScopeFactory scopeFactory,
        ILogger<AppointmentExpirationService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(
            TimeSpan.FromMinutes(1)
        );

        do
        {
            try
            {
                await ExpireAppointments(stoppingToken);
            }
            catch (OperationCanceledException)
                when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao expirar reservas temporárias."
                );
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task ExpireAppointments(
        CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();

        var context = scope.ServiceProvider
            .GetRequiredService<PetCareContext>();

        var now = DateTime.UtcNow;

        var expiredAppointments = await context.Appointments
            .Where(a =>
                a.Status == AppointmentStatus.PendingPayment &&
                a.HoldExpiresAt.HasValue &&
                a.HoldExpiresAt.Value <= now
            )
            .ToListAsync(cancellationToken);

        if (expiredAppointments.Count == 0)
            return;

        foreach (var appointment in expiredAppointments)
        {
            appointment.Status = AppointmentStatus.Expired;
        }

        await context.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "{Count} reservas temporárias expiradas.",
            expiredAppointments.Count
        );
    }
}
