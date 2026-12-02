using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Data.Services.Implementations
{
    public class CartService : ICartService
    {
        private readonly AppDbContext _context;

        public CartService(AppDbContext context)
        {
            _context = context;

        }

        // only the rows of THIS owner (logged-in user, or guest with a cookie)
        private IQueryable<CartItem> OwnerQuery(string? userId, string? guestId)
        {
            if (!string.IsNullOrEmpty(userId))
            {
                return _context.CartItems.Where(c => c.UserId == userId);
            }

            if (!string.IsNullOrEmpty(guestId))
            {
                return _context.CartItems.Where(c => c.UserId == null && c.GuestId == guestId);
            }

            // no owner at all → an empty result
            return _context.CartItems.Where(c => false);
        }


        public async Task<List<CartItem>> GetCartAsync(string? userId, string? guestId)
        {
            var items = await OwnerQuery(userId, guestId)
     .Include(c => c.Product)
         .ThenInclude(p => p.Images)
     .Include(c => c.ProductVariant!)
     .OrderBy(c => c.AddedAt)
     .ToListAsync();

            return items;
        }

        public async Task<string?> AddAsync(string? userId, string? guestId, int variantId, int quantity)
        {
            if (string.IsNullOrEmpty(userId) && string.IsNullOrEmpty(guestId))
            {
                return "Your cart could not be found. Please try again.";
            }

            if (quantity < 1)
            {
                quantity = 1;
            }

            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                .FirstOrDefaultAsync(v => v.Id == variantId);

            if (variant == null || !variant.Product.IsActive)
            {
                return "This product is not available.";
            }

            if (variant.StockQuantity == 0)
            {
                return "This option is sold out.";
            }

            var existing = await OwnerQuery(userId, guestId)
                .FirstOrDefaultAsync(c => c.ProductVariantId == variantId);

            var alreadyInCart = 0;
            if (existing != null)
            {
                alreadyInCart = existing.Quantity;
            }

            // compare like this (not alreadyInCart + quantity), so a huge number can never overflow
            if (quantity > variant.StockQuantity - alreadyInCart)
            {
                return "Only " + variant.StockQuantity + " available in stock (you already have " + alreadyInCart + " in your cart).";
            }

            var newQuantity = alreadyInCart + quantity;

            if (existing != null)
            {
                existing.Quantity = newQuantity;
            }
            else
            {
                var item = new CartItem();
                item.ProductId = variant.ProductId;
                item.ProductVariantId = variantId;
                item.Quantity = quantity;
                item.AddedAt = DateTime.Now;

                if (!string.IsNullOrEmpty(userId))
                {
                    item.UserId = userId;
                }
                else
                {
                    item.GuestId = guestId;
                }

                await _context.CartItems.AddAsync(item);
            }

            await _context.SaveChangesAsync();
            return null;
        }


        public async Task<string?> UpdateQuantityAsync(string? userId, string? guestId, int cartItemId, int quantity)
        {
            var item = await OwnerQuery(userId, guestId)
    .Include(c => c.ProductVariant!)
    .FirstOrDefaultAsync(c => c.Id == cartItemId);

            if (item == null)
            {
                return "This item was not found in your cart.";
            }

            if (quantity < 1)
            {
                _context.CartItems.Remove(item);
                await _context.SaveChangesAsync();
                return null;
            }

            if (quantity > item.ProductVariant.StockQuantity)
            {
                return "Only " + item.ProductVariant.StockQuantity + " available in stock.";
            }
            item.Quantity = quantity;
            await _context.SaveChangesAsync();
            return null;
        }

        public async Task RemoveAsync(string? userId, string? guestId, int cartItemId)
        {
            var item = await OwnerQuery(userId, guestId)
              .FirstOrDefaultAsync(c => c.Id == cartItemId);

            if (item != null)
            {
                _context.CartItems.Remove(item);
                await _context.SaveChangesAsync();
            }

        }

        public async Task MergeGuestCartAsync(string userId, string guestId)
        {
            var guestItems = await _context.CartItems
                .Where(c => c.UserId == null && c.GuestId == guestId)
                .Include(c => c.ProductVariant!)
                .ToListAsync();

            if (guestItems.Count == 0)
            {
                return;
            }

            var userItems = await _context.CartItems
                .Where(c => c.UserId == userId)
                .ToListAsync();

            foreach (var guestItem in guestItems)
            {
                var sameItem = userItems.FirstOrDefault(u => u.ProductVariantId == guestItem.ProductVariantId);

                if (sameItem != null)
                {
                    // same option in both carts → add the quantities, but never above the stock
                    var total = sameItem.Quantity + guestItem.Quantity;
                    var stock = guestItem.ProductVariant.StockQuantity;

                    if (total > stock)
                    {
                        total = stock;
                    }

                    sameItem.Quantity = total;
                    _context.CartItems.Remove(guestItem);
                }
                else
                {
                    // a new option → the row simply changes owner
                    guestItem.UserId = userId;
                    guestItem.GuestId = null;
                }
            }

            // an option that sold out in the meantime can end with quantity 0 → remove it
            _context.CartItems.RemoveRange(userItems.Where(u => u.Quantity < 1));

            await _context.SaveChangesAsync();
        }

        public async Task<int> GetCountAsync(string? userId, string? guestId)
        {
            var count = await OwnerQuery(userId, guestId).SumAsync(c => c.Quantity);
            return count;
        }

    }
}
