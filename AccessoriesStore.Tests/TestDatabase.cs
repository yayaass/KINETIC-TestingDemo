using AccessoriesStore.Data;
using AccessoriesStore.Models;
using Microsoft.EntityFrameworkCore;

namespace AccessoriesStore.Tests
{
    // A fresh, empty database that lives only in memory.
    // Every test makes its own one, so tests never touch each other and never touch your real SQL Server.
    public class TestDatabase
    {
        private readonly DbContextOptions<AppDbContext> _options;

        public TestDatabase()
        {
            _options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
        }

        public AppDbContext NewContext()
        {
            return new AppDbContext(_options);
        }

        // ===================== helpers that put test data in the database =====================

        public Category AddCategory(string name)
        {
            var category = new Category();
            category.Name = name;
            category.Description = name + " description";
            category.ImageUrl = name + ".jpg";

            using (var context = NewContext())
            {
                context.Categories.Add(category);
                context.SaveChanges();
            }

            return category;
        }

        // a product with ONE variant that holds the stock
        public Product AddProduct(Category category, string name, decimal price, int stock, bool isActive = true, int daysOld = 0)
        {
            var product = new Product();
            product.Name = name;
            product.Description = name + " description";
            product.Material = "Steel";
            product.Price = price;
            product.IsActive = isActive;
            product.CreatedAt = DateTime.Now.AddDays(-daysOld);
            product.CategoryId = category.Id;

            var variant = new ProductVariant();
            variant.Size = "M";
            variant.Color = "Black";
            variant.StockQuantity = stock;

            product.Variants = new List<ProductVariant>();
            product.Variants.Add(variant);

            using (var context = NewContext())
            {
                context.Products.Add(product);
                context.SaveChanges();
            }

            return product;
        }

        public ShippingZone AddZone(string governorate, decimal fee, bool isActive = true)
        {
            var zone = new ShippingZone();
            zone.Governorate = governorate;
            zone.Fee = fee;
            zone.EstimatedDeliveryDays = 2;
            zone.IsActive = isActive;

            using (var context = NewContext())
            {
                context.ShippingZones.Add(zone);
                context.SaveChanges();
            }

            return zone;
        }

        public Coupon AddCoupon(string code, bool isPercentage, decimal value, decimal minimumOrder = 0, int usageLimit = 10, int timesUsed = 0, int expiresInDays = 30, bool isActive = true)
        {
            var coupon = new Coupon();
            coupon.Code = code;
            coupon.IsPercentage = isPercentage;
            coupon.DiscountValue = value;
            coupon.MinimumOrderAmount = minimumOrder;
            coupon.UsageLimit = usageLimit;
            coupon.TimesUsed = timesUsed;
            coupon.ExpiryDate = DateTime.Now.AddDays(expiresInDays);
            coupon.IsActive = isActive;

            using (var context = NewContext())
            {
                context.Coupons.Add(coupon);
                context.SaveChanges();
            }

            return coupon;
        }

        public CartItem AddCartItem(string? userId, string? guestId, Product product, int quantity)
        {
            var item = new CartItem();
            item.UserId = userId;
            item.GuestId = guestId;
            item.ProductId = product.Id;
            item.ProductVariantId = product.Variants[0].Id;
            item.Quantity = quantity;
            item.AddedAt = DateTime.Now;

            using (var context = NewContext())
            {
                context.CartItems.Add(item);
                context.SaveChanges();
            }

            return item;
        }

        // an order that already exists in the database (stock is NOT changed)
        public Order AddOrder(Product product, int quantity, OrderStatus status)
        {
            var order = MakeCheckoutOrder("Cairo");
            order.OrderDate = DateTime.Now;
            order.Status = status;
            order.Subtotal = product.Price * quantity;
            order.ShippingFee = 50;
            order.DiscountAmount = 0;
            order.Total = order.Subtotal + 50;

            var item = new OrderItem();
            item.ProductId = product.Id;
            item.ProductVariantId = product.Variants[0].Id;
            item.Quantity = quantity;
            item.UnitPrice = product.Price;
            item.ProductName = product.Name;

            order.OrderItems = new List<OrderItem>();
            order.OrderItems.Add(item);

            using (var context = NewContext())
            {
                context.Orders.Add(order);
                context.SaveChanges();
            }

            return order;
        }

        // the order the checkout page builds before PlaceOrderAsync fills the rest
        public Order MakeCheckoutOrder(string governorate)
        {
            var order = new Order();
            order.ReceiverName = "Test Customer";
            order.Phone = "01000000000";
            order.Email = "buyer@test.com";
            order.Governorate = governorate;
            order.City = "Nasr City";
            order.AddressLine = "1 Test Street";
            order.PaymentMethod = PaymentMethod.CashOnDelivery;
            order.PaymentStatus = PaymentStatus.Unpaid;

            return order;
        }

        // ===================== helpers that read the database =====================

        public int GetStock(Product product)
        {
            int variantId = product.Variants[0].Id;

            using (var context = NewContext())
            {
                return context.ProductVariants.Single(v => v.Id == variantId).StockQuantity;
            }
        }

        public Coupon GetCoupon(string code)
        {
            using (var context = NewContext())
            {
                return context.Coupons.Single(c => c.Code == code);
            }
        }

        public OrderStatus GetOrderStatus(int orderId)
        {
            using (var context = NewContext())
            {
                return context.Orders.Single(o => o.Id == orderId).Status;
            }
        }

        public int CountCartItems()
        {
            using (var context = NewContext())
            {
                return context.CartItems.Count();
            }
        }

        public int CountOrders()
        {
            using (var context = NewContext())
            {
                return context.Orders.Count();
            }
        }
    }
}