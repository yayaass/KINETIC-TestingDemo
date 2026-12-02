using AccessoriesStore.Models;

namespace AccessoriesStore.Data.Services.Interfaces
{
    public interface IReviewService
    {
        // customer side
        Task<List<Review>> GetApprovedByProductAsync(int productId);
        Task<string?> GetReviewBlockReasonAsync(string userId, int productId);
        Task<string?> AddAsync(string userId, int productId, int rating, string comment);

        // admin side (filter: "pending", "approved" or "all")
        Task<List<Review>> GetAllAsync(string filter);
        Task ApproveAsync(int id);
        Task DeleteAsync(int id);
    }
}