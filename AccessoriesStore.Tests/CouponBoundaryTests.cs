using AccessoriesStore.Data.Services.Implementations;
using AccessoriesStore.Models;
using Xunit;

namespace AccessoriesStore.Tests
{
    // SVV demo: EP, BVA and decision-table tests for CouponService.Validate
    public class CouponBoundaryTests
    {
        private static CouponService CreateService()
        {
            var db = new TestDatabase();
            return new CouponService(db.NewContext());
        }

        // a good coupon: active, 10 days left, not used, minimum order 2000, limit 5
        private static Coupon MakeCoupon()
        {
            var coupon = new Coupon();
            coupon.Code = "TEST";
            coupon.IsPercentage = true;
            coupon.DiscountValue = 10;
            coupon.MinimumOrderAmount = 2000;
            coupon.ExpiryDate = DateTime.Now.AddDays(10);
            coupon.UsageLimit = 5;
            coupon.TimesUsed = 0;
            coupon.IsActive = true;

            return coupon;
        }

        // ---------- BVA: minimum order amount (limit = 2000) ----------

        public static TheoryData<decimal, bool> MinimumOrderCases => new TheoryData<decimal, bool>
        {
            { 0m, false },        // far below
            { 1999.99m, false },  // just below the boundary
            { 2000m, true },      // exactly on the boundary
            { 2000.01m, true },   // just above the boundary
            { 5000m, true }       // far above
        };

        [Theory]
        [MemberData(nameof(MinimumOrderCases))]
        public void Minimum_Order_Boundary(decimal subtotal, bool shouldBeAccepted)
        {
            var service = CreateService();
            var coupon = MakeCoupon();

            var error = service.Validate(coupon, subtotal);

            if (shouldBeAccepted)
            {
                Assert.Null(error);
            }
            else
            {
                Assert.NotNull(error);
                Assert.Contains("minimum order", error);
            }
        }

        // ---------- BVA: usage limit (limit = 5) ----------

        [Theory]
        [InlineData(0, true)]   // never used
        [InlineData(4, true)]   // one use left (just below the limit)
        [InlineData(5, false)]  // exactly at the limit
        [InlineData(6, false)]  // above the limit
        public void Usage_Limit_Boundary(int timesUsed, bool shouldBeAccepted)
        {
            var service = CreateService();
            var coupon = MakeCoupon();
            coupon.UsageLimit = 5;
            coupon.TimesUsed = timesUsed;

            var error = service.Validate(coupon, 3000m);

            if (shouldBeAccepted)
            {
                Assert.Null(error);
            }
            else
            {
                Assert.NotNull(error);
                Assert.Contains("usage limit", error);
            }
        }

        // ---------- BVA: expiry date ----------

        [Theory]
        [InlineData(-1, false)]  // expired yesterday
        [InlineData(0, true)]    // expires today (still valid)
        [InlineData(1, true)]    // expires tomorrow
        public void Expiry_Date_Boundary(int daysFromNow, bool shouldBeAccepted)
        {
            var service = CreateService();
            var coupon = MakeCoupon();
            coupon.ExpiryDate = DateTime.Now.AddDays(daysFromNow);

            var error = service.Validate(coupon, 3000m);

            if (shouldBeAccepted)
            {
                Assert.Null(error);
            }
            else
            {
                Assert.NotNull(error);
                Assert.Contains("expired", error);
            }
        }

        // ---------- Decision table: which error is reported first ----------
        // Conditions: isActive, isExpired, limitReached, belowMinimum
        // The expected message is the first failing rule in this order:
        // not active -> expired -> usage limit -> minimum order

        [Theory]
        [InlineData(false, true, true, true, "not active")]    // R1: everything is wrong
        [InlineData(false, false, false, false, "not active")] // R2: only inactive
        [InlineData(true, true, true, true, "expired")]        // R3: expired wins over the rest
        [InlineData(true, false, true, true, "usage limit")]   // R4: limit wins over minimum
        [InlineData(true, false, false, true, "minimum order")] // R5: only minimum fails
        [InlineData(true, false, false, false, null)]          // R6: everything fine
        public void Error_Priority_Decision_Table(bool isActive, bool isExpired, bool limitReached, bool belowMinimum, string? expectedPart)
        {
            var service = CreateService();
            var coupon = MakeCoupon();

            coupon.IsActive = isActive;

            if (isExpired)
            {
                coupon.ExpiryDate = DateTime.Now.AddDays(-1);
            }

            if (limitReached)
            {
                coupon.UsageLimit = 5;
                coupon.TimesUsed = 5;
            }

            decimal subtotal;
            if (belowMinimum)
            {
                subtotal = 1000m;
            }
            else
            {
                subtotal = 3000m;
            }

            var error = service.Validate(coupon, subtotal);

            if (expectedPart == null)
            {
                Assert.Null(error);
            }
            else
            {
                Assert.NotNull(error);
                Assert.Contains(expectedPart, error);
            }
        }
    }
}