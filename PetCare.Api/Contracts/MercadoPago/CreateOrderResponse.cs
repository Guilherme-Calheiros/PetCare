using System.Text.Json.Serialization;

namespace PetCare.Api.Contracts.MercadoPago;

public class CreateOrderResponse
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    [JsonPropertyName("checkout_url")]
    public string CheckoutUrl { get; set; } = string.Empty;
}