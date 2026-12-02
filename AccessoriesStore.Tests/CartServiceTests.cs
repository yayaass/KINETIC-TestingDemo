using AccessoriesStore.Data.Services.Implementations;
using Xunit;

namespace AccessoriesStore.Tests
{
    public class CartServiceTests
    {
        [Fact]
        public async Task Add_Puts_The_Item_In_A_Guest_Cart()
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 10);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var error = await service.AddAsync(null, "guest-1", product.Variants[0].Id, 2);

                Assert.Null(error);
                Assert.Equal(2, await service.GetCountAsync(null, "guest-1"));
            }
        }

        [Fact]
        public async Task Add_Refuses_More_Than_The_Stock()
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 3);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var first = await service.AddAsync(null, "guest-1", product.Variants[0].Id, 3);
                var second = await service.AddAsync(null, "guest-1", product.Variants[0].Id, 1);

                Assert.Null(first);
                Assert.NotNull(second);
                Assert.Contains("Only 3 available", second);
                Assert.Equal(3, await service.GetCountAsync(null, "guest-1"));
            }
        }

        [Fact]
        public async Task Add_Refuses_A_Sold_Out_Option()
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 0);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var error = await service.AddAsync(null, "guest-1", product.Variants[0].Id, 1);

                Assert.Equal("This option is sold out.", error);
            }
        }

        [Fact]
        public async Task Add_Refuses_An_Inactive_Product()
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 10, isActive: false);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var error = await service.AddAsync(null, "guest-1", product.Variants[0].Id, 1);

                Assert.Equal("This product is not available.", error);
            }
        }

        [Fact]
        public async Task Add_Without_An_Owner_Is_Refused()
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 10);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var noOwner = await service.AddAsync(null, null, product.Variants[0].Id, 1);
                var emptyOwner = await service.AddAsync("", "", product.Variants[0].Id, 1);

                Assert.Equal("Your cart could not be found. Please try again.", noOwner);
                Assert.Equal("Your cart could not be found. Please try again.", emptyOwner);
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-5)]
        public async Task Add_Turns_A_Wrong_Quantity_Into_One(int wrongQuantity)
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 10);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var error = await service.AddAsync(null, "guest-1", product.Variants[0].Id, wrongQuantity);

                Assert.Null(error);
                Assert.Equal(1, await service.GetCountAsync(null, "guest-1"));
            }
        }

        [Fact]
        public async Task Carts_Of_Different_Owners_Stay_Separate()
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 10);
            db.AddCartItem(null, "guest-1", product, 2);
            db.AddCartItem("user-1", null, product, 4);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                Assert.Equal(2, await service.GetCountAsync(null, "guest-1"));
                Assert.Equal(4, await service.GetCountAsync("user-1", null));
                Assert.Equal(0, await service.GetCountAsync(null, "guest-2"));
            }
        }

        [Fact]
        public async Task Another_Owner_Cannot_Change_Or_Remove_Your_Item()
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 10);
            var item = db.AddCartItem(null, "guest-1", product, 2);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var updateError = await service.UpdateQuantityAsync(null, "guest-2", item.Id, 5);
                await service.RemoveAsync(null, "guest-2", item.Id);

                Assert.Equal("This item was not found in your cart.", updateError);
                Assert.Equal(2, await service.GetCountAsync(null, "guest-1"));
            }
        }

        [Fact]
        public async Task Update_Cannot_Go_Above_The_Stock()
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 5);
            var item = db.AddCartItem(null, "guest-1", product, 1);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var error = await service.UpdateQuantityAsync(null, "guest-1", item.Id, 99);

                Assert.Equal("Only 5 available in stock.", error);
                Assert.Equal(1, await service.GetCountAsync(null, "guest-1"));
            }
        }

        [Fact]
        public async Task Update_To_Zero_Removes_The_Item()
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 5);
            var item = db.AddCartItem(null, "guest-1", product, 2);

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                var error = await service.UpdateQuantityAsync(null, "guest-1", item.Id, 0);

                Assert.Null(error);
                Assert.Equal(0, await service.GetCountAsync(null, "guest-1"));
            }
        }
        
        [Fact]
        public async Task Merging_A_Guest_Cart_Into_An_Account_Never_Goes_Above_The_Stock()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var chain = db.AddProduct(category, "Gold Chain", 500, 3);
            var ring = db.AddProduct(category, "Gold Ring", 300, 5);

            db.AddCartItem("user-1", null, chain, 2);   // already in the account cart
            db.AddCartItem(null, "guest-1", chain, 2);  // same chain in the guest cart: 2 + 2 is more than the stock of 3
            db.AddCartItem(null, "guest-1", ring, 2);   // a new item: it simply moves to the account

            using (var context = db.NewContext())
            {
                var service = new CartService(context);

                await service.MergeGuestCartAsync("user-1", "guest-1");

                var userItems = await service.GetCartAsync("user-1", null);
                var guestItems = await service.GetCartAsync(null, "guest-1");

                Assert.Equal(2, userItems.Count);
                Assert.Equal(3, userItems.Single(i => i.ProductId == chain.Id).Quantity);
                Assert.Equal(2, userItems.Single(i => i.ProductId == ring.Id).Quantity);
                Assert.Empty(guestItems);
            }
        }
    }
}