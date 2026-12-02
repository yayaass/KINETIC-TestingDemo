using AccessoriesStore.Data.Services.Implementations;
using Xunit;

namespace AccessoriesStore.Tests
{
    // Mark: EP for CouponService.GetByCodeAsync
    // Class 1: the same code typed in different ways (found)
    // Class 2: codes that do not exist (not found)
    public class MarkCouponCodeTests
    {
        [Theory]
        [InlineData("WELCOME15")]
        [InlineData("welcome15")]
        [InlineData("Welcome15")]
        [InlineData("  welcome15 ")]
        public async Task A_Valid_Code_Is_Found_However_It_Is_Typed(string typedCode)
        {
            var db = new TestDatabase();
            db.AddCoupon("WELCOME15", true, 15);
            var service = new CouponService(db.NewContext());

            var coupon = await service.GetByCodeAsync(typedCode);

            Assert.NotNull(coupon);
            Assert.Equal("WELCOME15", coupon.Code);
        }

        [Theory]
        [InlineData("WELCOME16")]
        [InlineData("WELCOME")]
        [InlineData("")]
        [InlineData("   ")]
        public async Task A_Code_That_Does_Not_Exist_Is_Not_Found(string typedCode)
        {
            var db = new TestDatabase();
            db.AddCoupon("WELCOME15", true, 15);
            var service = new CouponService(db.NewContext());

            var coupon = await service.GetByCodeAsync(typedCode);

            Assert.Null(coupon);
        }
    }
}