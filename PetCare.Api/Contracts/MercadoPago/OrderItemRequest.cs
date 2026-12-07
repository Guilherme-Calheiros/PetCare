using System.Text.Json.Serialization;

namespace PetCare.Api.Contracts.MercadoPago;

public class OrderItemRequest
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;
    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }
    [JsonPropertyName("unit_price")]
    public string UnitPrice { get; set; } = string.Empty;
}