using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Data.Services.Implementations
{
    public class ReviewService : IReviewService
    {
        private readonly AppDbContext _context;

        public ReviewService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Review>> GetApprovedByProductAsync(int productId)
        {
            var reviews = await _context.Reviews
                .Where(r => r.ProductId == productId && r.IsApproved)
                .Include(r => r.User)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return reviews;
        }

        // null = this user can review; otherwise the reason why not
        public async Task<string?> GetReviewBlockReasonAsync(string userId, int productId)
        {
            var purchased = await _context.OrderItems
                .AnyAsync(oi => oi.ProductId == productId
                             && oi.Order.UserId == userId
                             && oi.Order.Status == OrderStatus.Delivered);

            if (!purchased)
            {
                return "Only customers who received this product can review it.";
            }

            var alreadyReviewed = await _context.Reviews
                .AnyAsync(r => r.ProductId == productId && r.UserId == userId);

            if (alreadyReviewed)
            {
                return "You already reviewed this product.";
            }

            return null;
        }

        public async Task<string?> AddAsync(string userId, int productId, int rating, string comment)
        {
            // the rules are checked again here, because the browser can't be trusted
            var reason = await GetReviewBlockReasonAsync(userId, productId);

            if (reason != null)
            {
                return reason;
            }

            if (rating < 1 || rating > 5)
            {
                return "Rating must be between 1 and 5.";
            }

            var review = new Review();
            review.UserId = userId;
            review.ProductId = productId;
            review.Rating = rating;
            review.Comment = comment.Trim();
            review.IsApproved = false;
            review.CreatedAt = DateTime.Now;

            await _context.Reviews.AddAsync(review);
            await _context.SaveChangesAsync();

            return null;
        }

        public async Task<List<Review>> GetAllAsync(string filter)
        {
            var query = _context.Reviews
                .Include(r => r.Product)
                .Include(r => r.User)
                .AsQueryable();

            if (filter == "pending")
            {
                query = query.Where(r => !r.IsApproved);
            }
            else if (filter == "approved")
            {
                query = query.Where(r => r.IsApproved);
            }

            var reviews = await query.OrderByDescending(r => r.CreatedAt).ToListAsync();
            return reviews;
        }

        public async Task ApproveAsync(int id)
        {
            var review = await _context.Reviews.FindAsync(id);

            if (review != null)
            {
                review.IsApproved = true;
                await _context.SaveChangesAsync();
            }
        }

        public async Task DeleteAsync(int id)
        {
            var review = await _context.Reviews.FindAsync(id);

            if (review != null)
            {
                _context.Reviews.Remove(review);
                await _context.SaveChangesAsync();
            }
        }
    }
}