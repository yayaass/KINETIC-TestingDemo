namespace AccessoriesStore.Models
{
    public class NewsletterSubscriber
    {
        public int Id { get; set; }
        public string Email { get; set; }
        public string CouponCode { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
