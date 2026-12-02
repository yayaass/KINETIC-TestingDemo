namespace AccessoriesStore.Models
{
    public class WishlistItem
    {
        public int Id { get; set; }
        public DateTime AddedAt { get; set; }

        public int ProductId { get; set; }
        public Product Product { get; set; }

        public string UserId { get; set; }
        public ApplicationUser User { get; set; }
    }
}
