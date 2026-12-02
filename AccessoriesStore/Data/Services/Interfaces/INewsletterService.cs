using AccessoriesStore.Models;

namespace AccessoriesStore.Data.Services.Interfaces
{
    public class SubscribeResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string? CouponCode { get; set; }
    }

    public interface INewsletterService
    {
        Task<SubscribeResult> SubscribeAsync(string email);
        Task<List<NewsletterSubscriber>> GetAllAsync();
    }
}