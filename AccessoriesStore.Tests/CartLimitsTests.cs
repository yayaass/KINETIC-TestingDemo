using AccessoriesStore.Data.Services.Implementations;
using Xunit;

namespace AccessoriesStore.Tests
{
    public class CartLimitsTests
    {
        [Fact]
        public async Task A_Huge_Quantity_Cannot_Overflow_The_Cart_Quantity()
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 10);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var first = await service.AddAsync(null, "guest-1", product.Variants[0].Id, 1);
                var second = await service.AddAsync(null, "guest-1", product.Variants[0].Id, int.MaxValue);

                Assert.Null(first);
                Assert.NotNull(second);
                Assert.Equal(1, await service.GetCountAsync(null, "guest-1"));
            }
        }

        [Fact]
        public async Task A_Huge_Quantity_Is_Refused_Also_When_The_Cart_Is_Empty()
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 10);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var error = await service.AddAsync(null, "guest-1", product.Variants[0].Id, int.MaxValue);

                Assert.NotNull(error);
                Assert.Equal(0, await service.GetCountAsync(null, "guest-1"));
            }
        }

        [Fact]
        public async Task Adding_Exactly_The_Remaining_Stock_Is_Allowed()
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 5);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var first = await service.AddAsync(null, "guest-1", product.Variants[0].Id, 2);
                var second = await service.AddAsync(null, "guest-1", product.Variants[0].Id, 3);
                var third = await service.AddAsync(null, "guest-1", product.Variants[0].Id, 1);

                Assert.Null(first);
                Assert.Null(second);
                Assert.NotNull(third);
                Assert.Equal(5, await service.GetCountAsync(null, "guest-1"));
            }
        }
    }
}