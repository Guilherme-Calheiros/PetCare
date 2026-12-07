namespace PetCare.Api.Contracts.MercadoPago;

public record MercadoPagoOrderResult(
    string OrderId,
    string CheckoutUrl
);