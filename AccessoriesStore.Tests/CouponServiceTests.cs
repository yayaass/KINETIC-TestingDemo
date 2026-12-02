using AccessoriesStore.Data.Services.Implementations;
using AccessoriesStore.Models;
using Xunit;

namespace AccessoriesStore.Tests
{
    public class CouponServiceTests
    {
        private static CouponService CreateService()
        {
            var db = new TestDatabase();
            return new CouponService(db.NewContext());
        }

        // a good coupon: active, 10 days left, not used yet
        private static Coupon MakeCoupon(bool isPercentage, decimal value)
        {
            var coupon = new Coupon();
            coupon.Code = "TEST";
            coupon.IsPercentage = isPercentage;
            coupon.DiscountValue = value;
            coupon.MinimumOrderAmount = 0;
            coupon.ExpiryDate = DateTime.Now.AddDays(10);
            coupon.UsageLimit = 5;
            coupon.TimesUsed = 0;
            coupon.IsActive = true;

            return coupon;
        }

        [Fact]
        public void A_Good_Coupon_Is_Accepted()
        {
            var service = CreateService();

            var error = service.Validate(MakeCoupon(true, 10), 1000m);

            Assert.Null(error);
        }

        [Fact]
        public void A_Missing_Coupon_Is_Refused()
        {
            var service = CreateService();

            var error = service.Validate(null, 1000m);

            Assert.Equal("This coupon code doesn't exist.", error);
        }

        [Fact]
        public void An_Inactive_Coupon_Is_Refused()
        {
            var service = CreateService();
            var coupon = MakeCoupon(true, 10);
            coupon.IsActive = false;

            var error = service.Validate(coupon, 1000m);

            Assert.Equal("This coupon is not active.", error);
        }

        [Fact]
        public void An_Expired_Coupon_Is_Refused()
        {
            var service = CreateService();
            var coupon = MakeCoupon(true, 10);
            coupon.ExpiryDate = DateTime.Now.AddDays(-1);

            var error = service.Validate(coupon, 1000m);

            Assert.Equal("This coupon has expired.", error);
        }

        [Fact]
        public void A_Coupon_That_Expires_Today_Still_Works()
        {
            var service = CreateService();
            var coupon = MakeCoupon(true, 10);
            coupon.ExpiryDate = DateTime.Now;

            var error = service.Validate(coupon, 1000m);

            Assert.Null(error);
        }

        [Fact]
        public void A_Coupon_At_Its_Usage_Limit_Is_Refused()
        {
            var service = CreateService();
            var coupon = MakeCoupon(true, 10);
            coupon.UsageLimit = 5;
            coupon.TimesUsed = 5;

            var error = service.Validate(coupon, 1000m);

            Assert.Equal("This coupon has reached its usage limit.", error);
        }

        [Fact]
        public void A_Coupon_Needs_The_Minimum_Order_Amount()
        {
            var service = CreateService();
            var coupon = MakeCoupon(true, 10);
            coupon.MinimumOrderAmount = 2000;

            var error = service.Validate(coupon, 1000m);

            Assert.NotNull(error);
            Assert.Contains("minimum order", error);
        }

        [Theory]
        [InlineData(true, 10, 1000, 100)]    // 10 percent of 1000
        [InlineData(false, 150, 1000, 150)]  // a fixed 150 EGP
        [InlineData(false, 5000, 1000, 1000)] // a discount can never be bigger than the items
        [InlineData(true, 100, 250, 250)]    // 100 percent is the whole total, not more
        public void The_Discount_Is_Calculated_Correctly(bool isPercentage, int value, int subtotal, int expected)
        {
            var service = CreateService();
            var coupon = MakeCoupon(isPercentage, value);

            var discount = service.CalculateDiscount(coupon, subtotal);

            Assert.Equal((decimal)expected, discount);
        }

        [Fact]
        public void The_Discount_Is_Rounded_To_Two_Decimals()
        {
            var service = CreateService();
            var coupon = MakeCoupon(true, 33.333m);

            var discount = service.CalculateDiscount(coupon, 100m);

            Assert.Equal(33.33m, discount);
        }

        [Fact]
        public async Task A_Coupon_Code_Is_Found_Even_With_Spaces_And_Small_Letters()
        {
            var db = new TestDatabase();
            db.AddCoupon("WELCOME15", true, 15);
            var service = new CouponService(db.NewContext());

            var coupon = await service.GetByCodeAsync("  welcome15 ");

            Assert.NotNull(coupon);
            Assert.Equal("WELCOME15", coupon.Code);
        }
    }
}