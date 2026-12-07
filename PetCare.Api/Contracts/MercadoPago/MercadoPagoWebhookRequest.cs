using System.Text.Json.Serialization;

namespace PetCare.Api.Contracts.MercadoPago;

public class MercadoPagoWebhookRequest
{
    [JsonPropertyName("action")]
    public string Action { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public MercadoPagoOrderResponse Data { get; set; } = null!;
}