using System.ComponentModel.DataAnnotations;
using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Data.Services.Implementations
{
    public class NewsletterService : INewsletterService
    {
        private readonly AppDbContext _context;

        public NewsletterService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<SubscribeResult> SubscribeAsync(string email)
        {
            var result = new SubscribeResult();
            var cleanEmail = (email ?? "").Trim().ToLower();

            if (string.IsNullOrWhiteSpace(cleanEmail) || !new EmailAddressAttribute().IsValid(cleanEmail))
            {
                result.Success = false;
                result.Message = "Please enter a valid email.";
                return result;
            }

            // already on the list → give the same code back, create nothing
            var existing = await _context.NewsletterSubscribers
                .FirstOrDefaultAsync(s => s.Email == cleanEmail);

            if (existing != null)
            {
                result.Success = true;
                result.CouponCode = existing.CouponCode;
                result.Message = "You're already on our list! Your welcome code is " + existing.CouponCode + ". Enter it at checkout.";
                return result;
            }

            var code = await GenerateUniqueCodeAsync();

            var coupon = new Coupon();
            coupon.Code = code;
            coupon.IsPercentage = true;
            coupon.DiscountValue = 15;
            coupon.MinimumOrderAmount = 0;
            coupon.ExpiryDate = DateTime.Now.AddDays(30);
            coupon.UsageLimit = 1;
            coupon.TimesUsed = 0;
            coupon.IsActive = true;

            var subscriber = new NewsletterSubscriber();
            subscriber.Email = cleanEmail;
            subscriber.CouponCode = code;
            subscriber.CreatedAt = DateTime.Now;

            await _context.Coupons.AddAsync(coupon);
            await _context.NewsletterSubscribers.AddAsync(subscriber);

            try
            {
                // the coupon and the subscriber are saved together
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // two requests with the same email at the same moment: the unique index stopped one
                result.Success = false;
                result.Message = "This email is already registered.";
                return result;
            }

            result.Success = true;
            result.CouponCode = code;
            result.Message = "Welcome! Your code is " + code + " (15% off, one use, valid for 30 days). Enter it at checkout.";
            return result;
        }

        public async Task<List<NewsletterSubscriber>> GetAllAsync()
        {
            var subscribers = await _context.NewsletterSubscribers
                .OrderByDescending(s => s.CreatedAt)
                .ToListAsync();

            return subscribers;
        }

        // WELCOME15- + 6 random characters, without look-alikes (no 0/O, 1/I)
        private async Task<string> GenerateUniqueCodeAsync()
        {
            const string characters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

            while (true)
            {
                var suffix = new string(Enumerable.Range(0, 6)
                    .Select(i => characters[Random.Shared.Next(characters.Length)])
                    .ToArray());

                var code = "WELCOME15-" + suffix;
                var exists = await _context.Coupons.AnyAsync(c => c.Code == code);

                if (!exists)
                {
                    return code;
                }
            }
        }
    }
}