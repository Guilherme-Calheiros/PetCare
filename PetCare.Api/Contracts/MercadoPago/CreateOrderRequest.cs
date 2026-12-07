using System.Text.Json.Serialization;

namespace PetCare.Api.Contracts.MercadoPago;

public class CreateOrderRequest
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;
    [JsonPropertyName("processing_mode")]
    public string ProcessingMode { get; set; } = string.Empty;
    [JsonPropertyName("capture_mode")]
    public string CaptureMode { get; set; } = string.Empty;
    [JsonPropertyName("total_amount")]
    public string TotalAmount { get; set; } = string.Empty;
    [JsonPropertyName("external_reference")]
    public string ExternalReference { get; set; } = string.Empty;
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
    [JsonPropertyName("payer")]
    public PayerRequest Payer { get; set; } = new();
    [JsonPropertyName("items")]
    public List<OrderItemRequest> Items { get; set; } = [];
    [JsonPropertyName("expiration_time")]
    public string ExpirationTime { get; set; } = string.Empty;
}