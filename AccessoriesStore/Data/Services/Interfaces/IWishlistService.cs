using AccessoriesStore.Models;

namespace AccessoriesStore.Data.Services.Interfaces
{
    public interface IWishlistService
    {
        Task<List<Product>> GetWishlistAsync(string userId);
        Task<bool> IsInWishlistAsync(string userId, int productId);

        // returns true when the product is now in the wishlist, false when it was removed
        Task<bool> ToggleAsync(string userId, int productId);
    }
}