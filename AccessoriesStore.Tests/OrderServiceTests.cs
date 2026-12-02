using AccessoriesStore.Data;
using AccessoriesStore.Data.Services.Implementations;
using AccessoriesStore.Models;
using Xunit;

namespace AccessoriesStore.Tests
{
    public class OrderServiceTests
    {
        private static OrderService CreateService(AppDbContext context)
        {
            var cartService = new CartService(context);
            var couponService = new CouponService(context);

            return new OrderService(context, cartService, couponService);
        }

        // a store with one product (500 EGP), Cairo shipping (50 EGP) and 2 pieces in the cart of "guest-1"
        private static Product PrepareStore(TestDatabase db, int stock = 10, bool isActive = true)
        {
            var category = db.AddCategory("Chains");
            var product = db.AddProduct(category, "Gold Chain", 500, stock, isActive: isActive);
            db.AddZone("Cairo", 50);
            db.AddCartItem(null, "guest-1", product, 2);

            return product;
        }

        private static async Task<string?> PlaceOrderWithCoupon(TestDatabase db, string couponCode)
        {
            using (var context = db.NewContext())
            {
                var service = CreateService(context);
                var order = db.MakeCheckoutOrder("Cairo");

                return await service.PlaceOrderAsync(order, null, "guest-1", couponCode);
            }
        }

        // ===================== placing an order =====================

        [Fact]
        public async Task PlaceOrder_With_An_Empty_Cart_Is_Refused()
        {
            var db = new TestDatabase();
            db.AddZone("Cairo", 50);

            using (var context = db.NewContext())
            {
                var service = CreateService(context);
                var order = db.MakeCheckoutOrder("Cairo");

                var error = await service.PlaceOrderAsync(order, null, "guest-1", null);

                Assert.Equal("Your cart is empty.", error);
            }

            Assert.Equal(0, db.CountOrders());
        }

        [Fact]
        public async Task PlaceOrder_Works_Reduces_The_Stock_And_Empties_The_Cart()
        {
            var db = new TestDatabase();
            var product = PrepareStore(db);

            using (var context = db.NewContext())
            {
                var service = CreateService(context);
                var order = db.MakeCheckoutOrder("Cairo");

                var error = await service.PlaceOrderAsync(order, null, "guest-1", null);

                Assert.Null(error);
                Assert.Equal(1000m, order.Subtotal);
                Assert.Equal(50m, order.ShippingFee);
                Assert.Equal(1050m, order.Total);
                Assert.Equal(OrderStatus.Pending, order.Status);
            }

            Assert.Equal(8, db.GetStock(product));
            Assert.Equal(0, db.CountCartItems());
            Assert.Equal(1, db.CountOrders());
        }

        [Fact]
        public async Task PlaceOrder_Is_Refused_When_There_Is_Not_Enough_Stock()
        {
            var db = new TestDatabase();
            var product = PrepareStore(db, stock: 1);

            using (var context = db.NewContext())
            {
                var service = CreateService(context);
                var order = db.MakeCheckoutOrder("Cairo");

                var error = await service.PlaceOrderAsync(order, null, "guest-1", null);

                Assert.NotNull(error);
                Assert.Contains("Not enough stock", error);
            }

            Assert.Equal(1, db.GetStock(product));
            Assert.Equal(0, db.CountOrders());
        }

        [Fact]
        public async Task PlaceOrder_Is_Refused_For_An_Inactive_Product()
        {
            var db = new TestDatabase();
            PrepareStore(db, isActive: false);

            using (var context = db.NewContext())
            {
                var service = CreateService(context);
                var order = db.MakeCheckoutOrder("Cairo");

                var error = await service.PlaceOrderAsync(order, null, "guest-1", null);

                Assert.NotNull(error);
                Assert.Contains("no longer available", error);
            }

            Assert.Equal(0, db.CountOrders());
        }

        [Fact]
        public async Task PlaceOrder_Is_Refused_For_A_Governorate_We_Do_Not_Deliver_To()
        {
            var db = new TestDatabase();
            PrepareStore(db);

            using (var context = db.NewContext())
            {
                var service = CreateService(context);
                var order = db.MakeCheckoutOrder("Atlantis");

                var error = await service.PlaceOrderAsync(order, null, "guest-1", null);

                Assert.Equal("We don't deliver to this governorate yet.", error);
            }

            Assert.Equal(0, db.CountOrders());
        }

        // ===================== coupons =====================

        [Fact]
        public async Task PlaceOrder_With_A_Percentage_Coupon_Gives_The_Discount_And_Counts_The_Use()
        {
            var db = new TestDatabase();
            PrepareStore(db);
            db.AddCoupon("SAVE10", true, 10);

            using (var context = db.NewContext())
            {
                var service = CreateService(context);
                var order = db.MakeCheckoutOrder("Cairo");

                // lower case on purpose: the code is cleaned first
                var error = await service.PlaceOrderAsync(order, null, "guest-1", "save10");

                Assert.Null(error);
                Assert.Equal(100m, order.DiscountAmount);
                Assert.Equal(950m, order.Total);
            }

            Assert.Equal(1, db.GetCoupon("SAVE10").TimesUsed);
        }

        [Fact]
        public async Task PlaceOrder_Refuses_An_Unknown_Coupon()
        {
            var db = new TestDatabase();
            var product = PrepareStore(db);

            var error = await PlaceOrderWithCoupon(db, "NOPE");

            Assert.Equal("This coupon code doesn't exist.", error);
            Assert.Equal(10, db.GetStock(product));
            Assert.Equal(0, db.CountOrders());
        }

        [Fact]
        public async Task PlaceOrder_Refuses_An_Expired_Coupon()
        {
            var db = new TestDatabase();
            var product = PrepareStore(db);
            db.AddCoupon("OLD", true, 10, expiresInDays: -5);

            var error = await PlaceOrderWithCoupon(db, "OLD");

            Assert.Equal("This coupon has expired.", error);
            Assert.Equal(10, db.GetStock(product));
            Assert.Equal(0, db.CountOrders());
        }

        [Fact]
        public async Task PlaceOrder_Refuses_A_Coupon_That_Reached_Its_Limit()
        {
            var db = new TestDatabase();
            PrepareStore(db);
            db.AddCoupon("FULL", true, 10, usageLimit: 3, timesUsed: 3);

            var error = await PlaceOrderWithCoupon(db, "FULL");

            Assert.NotNull(error);
            Assert.Contains("usage limit", error);
            Assert.Equal(0, db.CountOrders());
        }

        [Fact]
        public async Task PlaceOrder_Refuses_A_Coupon_When_The_Order_Is_Too_Small()
        {
            var db = new TestDatabase();
            PrepareStore(db);
            db.AddCoupon("BIGONLY", true, 10, minimumOrder: 5000);

            var error = await PlaceOrderWithCoupon(db, "BIGONLY");

            Assert.NotNull(error);
            Assert.Contains("minimum order", error);
            Assert.Equal(0, db.CountOrders());
        }

        // ===================== status changes =====================

        [Theory]
        [InlineData(OrderStatus.Pending, OrderStatus.Confirmed)]
        [InlineData(OrderStatus.Pending, OrderStatus.Cancelled)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.Shipped)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.Cancelled)]
        [InlineData(OrderStatus.Shipped, OrderStatus.Delivered)]
        public async Task ChangeStatus_Allows_The_Normal_Moves(OrderStatus currentStatus, OrderStatus newStatus)
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 10);
            var order = db.AddOrder(product, 1, currentStatus);

            using (var context = db.NewContext())
            {
                var service = CreateService(context);
                var error = await service.ChangeStatusAsync(order.Id, newStatus);

                Assert.Null(error);
            }

            Assert.Equal(newStatus, db.GetOrderStatus(order.Id));
        }

        [Theory]
        [InlineData(OrderStatus.Pending, OrderStatus.Shipped)]
        [InlineData(OrderStatus.Pending, OrderStatus.Delivered)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.Pending)]
        [InlineData(OrderStatus.Confirmed, OrderStatus.Delivered)]
        [InlineData(OrderStatus.Shipped, OrderStatus.Cancelled)]
        [InlineData(OrderStatus.Shipped, OrderStatus.Confirmed)]
        [InlineData(OrderStatus.Delivered, OrderStatus.Cancelled)]
        [InlineData(OrderStatus.Delivered, OrderStatus.Shipped)]
        [InlineData(OrderStatus.Cancelled, OrderStatus.Confirmed)]
        public async Task ChangeStatus_Refuses_The_Moves_That_Are_Not_Allowed(OrderStatus currentStatus, OrderStatus newStatus)
        {
            var db = new TestDatabase();
            var product = db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 10);
            var order = db.AddOrder(product, 1, currentStatus);

            using (var context = db.NewContext())
            {
                var service = CreateService(context);
                var error = await service.ChangeStatusAsync(order.Id, newStatus);

                Assert.NotNull(error);
                Assert.Contains("You can't change an order from", error);
            }

            // the status did not change
            Assert.Equal(currentStatus, db.GetOrderStatus(order.Id));
        }

        [Fact]
        public async Task ChangeStatus_Says_When_The_Order_Does_Not_Exist()
        {
            var db = new TestDatabase();

            using (var context = db.NewContext())
            {
                var service = CreateService(context);
                var error = await service.ChangeStatusAsync(999, OrderStatus.Confirmed);

                Assert.Equal("Order not found.", error);
            }
        }

        [Fact]
        public async Task Cancelling_An_Order_Gives_Back_The_Stock_And_The_Coupon_Use()
        {
            var db = new TestDatabase();
            var product = PrepareStore(db);
            db.AddCoupon("SAVE10", true, 10);

            var order = db.MakeCheckoutOrder("Cairo");

            using (var context = db.NewContext())
            {
                var service = CreateService(context);
                var placeError = await service.PlaceOrderAsync(order, null, "guest-1", "SAVE10");

                Assert.Null(placeError);
            }

            // after ordering: 2 pieces left the stock and the coupon was used once
            Assert.Equal(8, db.GetStock(product));
            Assert.Equal(1, db.GetCoupon("SAVE10").TimesUsed);

            using (var context = db.NewContext())
            {
                var service = CreateService(context);
                var cancelError = await service.ChangeStatusAsync(order.Id, OrderStatus.Cancelled);

                Assert.Null(cancelError);
            }

            // after cancelling: everything is back
            Assert.Equal(10, db.GetStock(product));
            Assert.Equal(0, db.GetCoupon("SAVE10").TimesUsed);
            Assert.Equal(OrderStatus.Cancelled, db.GetOrderStatus(order.Id));
        }
    }
}