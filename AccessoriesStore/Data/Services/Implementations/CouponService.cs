using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Data.Services.Implementations
{
    public class CouponService : ICouponService
    {
        private readonly AppDbContext _context;

        public CouponService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<Coupon>> GetAllAsync()
        {
            var data = await _context.Coupons
                .OrderByDescending(c => c.ExpiryDate)
                .ToListAsync();

            return data;
        }

        public async Task<Coupon> GetByIdAsync(int id)
        {
            var coupon = await _context.Coupons.FindAsync(id);
            return coupon;
        }

        public async Task AddAsync(Coupon coupon)
        {
            await _context.Coupons.AddAsync(coupon);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateAsync(Coupon coupon)
        {
            _context.Coupons.Update(coupon);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var coupon = await _context.Coupons.FindAsync(id);

            if (coupon != null)
            {
                _context.Coupons.Remove(coupon);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<Coupon?> GetByCodeAsync(string code)
        {
            var cleanCode = code.Trim().ToUpper();
            var coupon = await _context.Coupons.FirstOrDefaultAsync(c => c.Code == cleanCode);
            return coupon;
        }

        // returns an error message, or null when the coupon can be used
        public string? Validate(Coupon? coupon, decimal subtotal)
        {
            if (coupon == null)
            {
                return "This coupon code doesn't exist.";
            }

            if (!coupon.IsActive)
            {
                return "This coupon is not active.";
            }

            if (coupon.ExpiryDate.Date < DateTime.Now.Date)
            {
                return "This coupon has expired.";
            }

            if (coupon.TimesUsed >= coupon.UsageLimit)
            {
                return "This coupon has reached its usage limit.";
            }

            if (subtotal <= coupon.MinimumOrderAmount)
            {
                return "This coupon needs a minimum order of " + coupon.MinimumOrderAmount + " EGP.";
            }

            return null;
        }

        public decimal CalculateDiscount(Coupon coupon, decimal subtotal)
        {
            decimal discount;

            if (coupon.IsPercentage)
            {
                discount = subtotal * coupon.DiscountValue / 100;
            }
            else
            {
                discount = coupon.DiscountValue;
            }

            // a discount can never be bigger than the items total
            if (discount > subtotal)
            {
                discount = subtotal;
            }

            return Math.Round(discount, 2);
        }

    }
}