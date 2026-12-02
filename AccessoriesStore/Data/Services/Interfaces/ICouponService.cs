using AccessoriesStore.Models;

namespace AccessoriesStore.Data.Services.Interfaces
{
    public interface ICouponService
    {
        Task<List<Coupon>> GetAllAsync();
        Task<Coupon> GetByIdAsync(int id);
        Task AddAsync(Coupon coupon);
        Task UpdateAsync(Coupon coupon);
        Task DeleteAsync(int id);
        Task<Coupon?> GetByCodeAsync(string code);
        string? Validate(Coupon? coupon, decimal subtotal);
        decimal CalculateDiscount(Coupon coupon, decimal subtotal);
    }
}
