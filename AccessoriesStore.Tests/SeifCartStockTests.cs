using AccessoriesStore.Data.Services.Implementations;
using Xunit;

namespace AccessoriesStore.Tests
{
    // Seif: BVA for the cart stock limit (the product has 5 in stock)
    public class SeifCartStockTests
    {
        [Theory]
        [InlineData(1, true)]   // far below the stock
        [InlineData(4, true)]   // just below the stock
        [InlineData(5, true)]   // exactly the stock
        [InlineData(6, false)]  // just above the stock
        public async Task Adding_To_The_Cart_Respects_The_Stock_Limit(int quantity, bool shouldBeAccepted)
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 5);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var error = await service.AddAsync(null, "guest-1", product.Variants[0].Id, quantity);

                if (shouldBeAccepted)
                {
                    Assert.Null(error);
                    Assert.Equal(quantity, await service.GetCountAsync(null, "guest-1"));
                }
                else
                {
                    Assert.NotNull(error);
                    Assert.Equal(0, await service.GetCountAsync(null, "guest-1"));
                }
            }
        }
    }
}