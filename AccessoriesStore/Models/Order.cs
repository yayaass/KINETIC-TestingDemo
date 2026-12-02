namespace AccessoriesStore.Models
{
    public class Order
    {
        public int Id { get; set; }
        public DateTime OrderDate { get; set; }
        public OrderStatus Status { get; set; }
        public PaymentMethod PaymentMethod { get; set; }
        public PaymentStatus PaymentStatus { get; set; }

        // card payment (test mode): only the brand, the last 4 digits and a reference are kept,
        // never the full card number or the CVV
        public string? CardBrand { get; set; }
        public string? CardLast4 { get; set; }
        public string? PaymentReference { get; set; }

        public string ReceiverName { get; set; }
        public string Phone { get; set; }
        public string Governorate { get; set; }
        public string City { get; set; }
        public string AddressLine { get; set; }
        public string? Notes { get; set; }

        public decimal Subtotal { get; set; }
        public decimal ShippingFee { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal Total { get; set; }

        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }
        public string? Email { get; set; }

        public int? CouponId { get; set; }
        public Coupon? Coupon { get; set; }

        public List<OrderItem> OrderItems { get; set; }
    }
}