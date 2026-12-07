namespace PetCare.Api.Contracts.MercadoPago;

public class MercadoPagoTransactionResponse
{
    public List<MercadoPagoPaymentResponse> Payments { get; set; } = [];
}