namespace AccessoriesStore.Models
{
    public class CartItem
    {
        public int Id { get; set; }
        public int Quantity { get; set; }
        public DateTime AddedAt { get; set; }

        public string? UserId { get; set; }
        public ApplicationUser? User { get; set; }
        public string? GuestId { get; set; }

        public int ProductId { get; set; }
        public Product Product { get; set; }

        public int ProductVariantId { get; set; }
        public ProductVariant ProductVariant { get; set; }
    }
}
