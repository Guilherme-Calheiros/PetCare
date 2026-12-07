using System.Text.Json.Serialization;

namespace PetCare.Api.Contracts.MercadoPago;

public class MercadoPagoOrderResponse
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("external_reference")]
    public string ExternalReference { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    [JsonPropertyName("status_detail")]
    public string StatusDetail { get; set; } = string.Empty;

    [JsonPropertyName("last_updated_date")]
    public DateTime LastUpdatedDate { get; set; }

    [JsonPropertyName("transactions")]
    public MercadoPagoTransactionResponse Transactions { get; set; } = new();
}