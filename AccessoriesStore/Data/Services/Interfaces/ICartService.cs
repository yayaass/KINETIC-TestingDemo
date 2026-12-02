using AccessoriesStore.Models;

namespace AccessoriesStore.Data.Services.Interfaces
{
    public interface ICartService
    {
        Task<List<CartItem>> GetCartAsync(string? userId, string? guestId);

        // the next three return an error message, or null when it worked
        Task<string?> AddAsync(string? userId, string? guestId, int variantId, int quantity);
        Task<string?> UpdateQuantityAsync(string? userId, string? guestId, int cartItemId, int quantity);
       Task RemoveAsync(string? userId, string? guestId, int cartItemId);

        Task MergeGuestCartAsync(string userId, string guestId);
        Task<int> GetCountAsync(string? userId, string? guestId);

    }
}
