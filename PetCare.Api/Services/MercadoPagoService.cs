using System.Xml;
using System.Globalization;
using System.Net.Http.Headers;
using Microsoft.Extensions.Options;
using PetCare.Api.Configurations;
using PetCare.Api.Contracts.MercadoPago;
using System.Text.Json;

namespace PetCare.Api.Services;

public class MercadoPagoService
{
    private readonly HttpClient _httpClient;
    private readonly MercadoPagoOptions _options;

    public MercadoPagoService(
        HttpClient httpClient,
        IOptions<MercadoPagoOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<MercadoPagoOrderResult> CreateOrderAsync(
        Guid paymentId,
        decimal amount,
        string serviceName,
        string payerEmail,
        DateTime holdExpiresAt
    )
    {
        if (paymentId == Guid.Empty)
            throw new ArgumentException("O ID do pagamento é inválido.");

        if (amount <= 0)
            throw new ArgumentException("O valor do pagamento deve ser maior que zero.");

        if (string.IsNullOrWhiteSpace(serviceName))
            throw new ArgumentException("O nome do serviço é obrigatório.");

        if (string.IsNullOrWhiteSpace(payerEmail))
            throw new ArgumentException("O e-mail do pagador é obrigatório.");

        var remainingTime = holdExpiresAt - DateTime.UtcNow;

        if (remainingTime <= TimeSpan.FromSeconds(60))
        {
            throw new InvalidOperationException(
                "A reserva está próxima de expirar ou já expirou."
            );
        }

        var expirationTime = XmlConvert.ToString(
            TimeSpan.FromSeconds(
                Math.Floor(remainingTime.TotalSeconds - 30)
            )
        );

        var request = new CreateOrderRequest
        {
            Type = "online",
            ProcessingMode = "manual",
            CaptureMode = "automatic_async",
            TotalAmount = amount.ToString("F2", CultureInfo.InvariantCulture),
            ExternalReference = paymentId.ToString(),
            Description = serviceName,
            Payer = new PayerRequest
            {
                Email = payerEmail
            },
            ExpirationTime = expirationTime,
            Items = [
                new OrderItemRequest {
                    Title = serviceName,
                    Quantity = 1,
                    UnitPrice = amount.ToString("F2", CultureInfo.InvariantCulture)
                }
            ]
        };

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "https://api.mercadopago.com/v1/orders"
        );

        httpRequest.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                _options.AccessToken
            );

        httpRequest.Headers.Add(
            "X-Idempotency-Key",
            paymentId.ToString()
        );

        httpRequest.Content = JsonContent.Create(request);

        using var response = await _httpClient.SendAsync(httpRequest);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();

            throw new HttpRequestException(
                $"Erro ao criar Order no Mercado Pago. " +
                $"Status: {(int)response.StatusCode}. " +
                $"Resposta: {errorContent}"
            );
        }

        var result = await response.Content
            .ReadFromJsonAsync<CreateOrderResponse>();

        if (result is null ||
            string.IsNullOrWhiteSpace(result.Id) ||
            string.IsNullOrWhiteSpace(result.CheckoutUrl))
        {
            throw new InvalidOperationException(
                "O Mercado Pago retornou uma resposta inválida."
            );
        }

        return new MercadoPagoOrderResult(
            result.Id,
            result.CheckoutUrl
        );
    }


    public async Task<JsonElement> GetOrderAsync(string orderId)
    {
        if (string.IsNullOrWhiteSpace(orderId))
            throw new ArgumentException("O ID da Order é inválido.");

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"https://api.mercadopago.com/v1/orders/{Uri.EscapeDataString(orderId)}"
        );

        httpRequest.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                _options.AccessToken
            );

        using var response = await _httpClient.SendAsync(httpRequest);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();

            throw new HttpRequestException(
                $"Erro ao consultar Order no Mercado Pago. " +
                $"Status: {(int)response.StatusCode}. " +
                $"Resposta: {errorContent}"
            );
        }

        var result = await response.Content.ReadFromJsonAsync<JsonElement>();

        if (result.ValueKind != JsonValueKind.Object)
        {
            throw new InvalidOperationException(
                "O Mercado Pago retornou uma resposta inválida ao consultar a Order."
            );
        }

        return result;
    }


    public async Task CancelOrderAsync(string orderId)
    {
        if (string.IsNullOrWhiteSpace(orderId))
            throw new ArgumentException("O ID da Order é inválido.");

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://api.mercadopago.com/v1/orders/{orderId}/cancel"
        );

        httpRequest.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                _options.AccessToken
            );

        httpRequest.Headers.Add(
            "X-Idempotency-Key",
            Guid.NewGuid().ToString()
        );

        using var response = await _httpClient.SendAsync(httpRequest);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();

            throw new HttpRequestException(
                $"Erro ao cancelar Order no Mercado Pago. " +
                $"Status: {(int)response.StatusCode}. " +
                $"Resposta: {errorContent}"
            );
        }
    }
}