using System.Text.Json.Serialization;

namespace PetCare.Api.Contracts.MercadoPago;

public class PayerRequest
{
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;
}