using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using PetCare.Api.Configurations;
using PetCare.Api.Contracts.MercadoPago;
using PetCare.Api.Services;

namespace PetCare.Api.Endpoints;

public static class WebhookEndpoints
{
    public static void MapWebhookEndpoints(this WebApplication app)
    {
        app.MapPost("/webhooks/mercadopago", async (
            HttpRequest request,
            IOptions<MercadoPagoOptions> options,
            [FromServices] WebhookService webhookService) =>
        {
            var xSignature = request.Headers["x-signature"].ToString();
            var xRequestId = request.Headers["x-request-id"].ToString();
            var dataId = request.Query["data.id"].ToString();

            var isValid = ValidateSignature(
                xSignature,
                xRequestId,
                dataId,
                options.Value.WebhookSecret
            );

            if (!isValid)
            {
                return Results.Unauthorized();
            }

            var notification = await request.ReadFromJsonAsync<MercadoPagoWebhookRequest>();

            if (notification == null)
            {
                return Results.BadRequest("Corpo da requisição inválido.");
            }

            await webhookService.ProcessOrderAsync(notification.Data);

            return Results.Ok();
        })
        .WithTags("Webhooks")
        .AllowAnonymous();
    }

    private static bool ValidateSignature(
        string xSignature,
        string xRequestId,
        string dataId,
        string secret)
    {
        if (string.IsNullOrWhiteSpace(xSignature) ||
            string.IsNullOrWhiteSpace(xRequestId) ||
            string.IsNullOrWhiteSpace(dataId) ||
            string.IsNullOrWhiteSpace(secret))
        {
            Console.WriteLine("Dados necessários para validar a assinatura ausentes.");
            return false;
        }

        string? timestamp = null;
        string? receivedHash = null;

        var signatureParts = xSignature.Split(',');

        foreach (var part in signatureParts)
        {
            var values = part.Trim().Split('=', 2);

            if (values.Length != 2)
                continue;

            var key = values[0].Trim();
            var value = values[1].Trim();

            if (key == "ts")
                timestamp = value;

            if (key == "v1")
                receivedHash = value;
        }

        if (string.IsNullOrWhiteSpace(timestamp) ||
            string.IsNullOrWhiteSpace(receivedHash))
        {
            Console.WriteLine("Timestamp ou hash não encontrado na assinatura.");
            return false;
        }

        // Normaliza o ID antes de montar o manifesto.
        dataId = dataId.ToLowerInvariant();

        var manifest =
            $"id:{dataId};request-id:{xRequestId};ts:{timestamp};";

        var secretBytes = Encoding.UTF8.GetBytes(secret);
        var manifestBytes = Encoding.UTF8.GetBytes(manifest);

        using var hmac = new HMACSHA256(secretBytes);

        var calculatedHash = hmac.ComputeHash(manifestBytes);

        try
        {
            var receivedHashBytes =
                Convert.FromHexString(receivedHash);

            var isValid = CryptographicOperations.FixedTimeEquals(
                calculatedHash,
                receivedHashBytes
            );

            Console.WriteLine($"Timestamp extraído: {timestamp}");
            Console.WriteLine($"Tamanho do hash recebido: {receivedHashBytes.Length} bytes");
            Console.WriteLine($"Assinatura corresponde: {isValid}");

            return isValid;
        }
        catch (FormatException)
        {
            Console.WriteLine("Hash recebido não está em formato hexadecimal.");
            return false;
        }
    }
}
