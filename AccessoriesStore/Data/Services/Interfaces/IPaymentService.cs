namespace AccessoriesStore.Data.Services.Interfaces
{
    public class CardPayment
    {
        public string? CardNumber { get; set; }
        public string? CardName { get; set; }
        public string? CardExpiry { get; set; }
        public string? CardCvv { get; set; }
    }

    public class PaymentResult
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public string? Brand { get; set; }
        public string? Last4 { get; set; }
        public string? Reference { get; set; }
    }

    public interface IPaymentService
    {
        // checks the card fields, returns "field name -> error message" (empty = all good)
        Dictionary<string, string> ValidateCard(CardPayment card);

        // "charges" the card (TEST MODE: nothing real happens)
        Task<PaymentResult> ChargeAsync(CardPayment card);
    }
}