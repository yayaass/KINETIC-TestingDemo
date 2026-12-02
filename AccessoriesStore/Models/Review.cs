namespace AccessoriesStore.Models
{
    public class Review
    {
        public int Id { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; }
        public string? ImageUrl { get; set; }
        public bool IsApproved { get; set; }//lets the admin check a review before it appears on the site, so spam or bad words never show up.
        public DateTime CreatedAt { get; set; }

        public int ProductId { get; set; }
        public Product Product { get; set; }

        public string UserId { get; set; }
        public ApplicationUser User { get; set; }
    }
}
