using AccessoriesStore.Data.Services.Implementations;
using AccessoriesStore.Models;
using Xunit;

namespace AccessoriesStore.Tests
{
    // Ramy: EP and BVA for CouponService.CalculateDiscount
    // Rule: a discount can never be bigger than the items total (cap = subtotal)
    public class RamyDiscountTests
    {
        private static CouponService CreateService()
        {
            var db = new TestDatabase();
            return new CouponService(db.NewContext());
        }

        public static TheoryData<bool, decimal, decimal, decimal> DiscountCases => new TheoryData<bool, decimal, decimal, decimal>
        {
            // percentage coupons: isPercentage, value, subtotal, expected discount
            { true, 25m, 800m, 200m },
            { true, 50m, 1000m, 500m },

            // fixed coupons around the cap (subtotal = 1000)
            { false, 0.01m, 1000m, 0.01m },       // smallest allowed discount
            { false, 999.99m, 1000m, 999.99m },   // just below the cap
            { false, 1000m, 1000m, 1000m },       // exactly on the cap
            { false, 1000.01m, 1000m, 1000m },    // just above the cap: reduced to 1000
            { false, 5000m, 1000m, 1000m }        // far above the cap
        };

        [Theory]
        [MemberData(nameof(DiscountCases))]
        public void Discount_Is_Correct_And_Never_Bigger_Than_The_Total(bool isPercentage, decimal value, decimal subtotal, decimal expected)
        {
            var service = CreateService();

            var coupon = new Coupon();
            coupon.IsPercentage = isPercentage;
            coupon.DiscountValue = value;

            var discount = service.CalculateDiscount(coupon, subtotal);

            Assert.Equal(expected, discount);
        }
    }
}