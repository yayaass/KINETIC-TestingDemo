using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Data.Services.Implementations
{
    public class WishlistService : IWishlistService
    {
        private readonly AppDbContext _context;

        public WishlistService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Product>> GetWishlistAsync(string userId)
        {
            var items = await _context.WishlistItems
                .Where(w => w.UserId == userId)
                .Include(w => w.Product).ThenInclude(p => p.Category)
                .Include(w => w.Product).ThenInclude(p => p.Images)
                .Include(w => w.Product).ThenInclude(p => p.Variants)
                .OrderByDescending(w => w.AddedAt)
                .ToListAsync();

            // switched-off products are hidden (the rows stay, in case the admin switches them back on)
            var products = items
                .Select(w => w.Product)
                .Where(p => p.IsActive)
                .ToList();

            return products;
        }

        public async Task<bool> IsInWishlistAsync(string userId, int productId)
        {
            var exists = await _context.WishlistItems
                .AnyAsync(w => w.UserId == userId && w.ProductId == productId);

            return exists;
        }

        public async Task<bool> ToggleAsync(string userId, int productId)
        {
            var existing = await _context.WishlistItems
                .FirstOrDefaultAsync(w => w.UserId == userId && w.ProductId == productId);

            if (existing != null)
            {
                _context.WishlistItems.Remove(existing);
                await _context.SaveChangesAsync();
                return false;
            }

            var product = await _context.Products.FindAsync(productId);

            if (product == null || !product.IsActive)
            {
                return false;
            }

            var item = new WishlistItem();
            item.UserId = userId;
            item.ProductId = productId;
            item.AddedAt = DateTime.Now;

            await _context.WishlistItems.AddAsync(item);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // a double-click hit the unique index: the product is already saved
            }

            return true;
        }
    }
}