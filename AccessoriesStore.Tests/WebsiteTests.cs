using System.Net;
using AccessoriesStore.Models;
using Xunit;

namespace AccessoriesStore.Tests
{
    public class WebsiteTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public WebsiteTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        // the 8 admin pages that the admin menu links to
        public static IEnumerable<object[]> AdminPages()
        {
            yield return new object[] { "/AdminDashboard" };
            yield return new object[] { "/AdminCategory" };
            yield return new object[] { "/AdminProduct" };
            yield return new object[] { "/AdminShippingZone" };
            yield return new object[] { "/AdminCoupon" };
            yield return new object[] { "/AdminOrder" };
            yield return new object[] { "/AdminReview" };
            yield return new object[] { "/AdminNewsletter" };
        }

        // ===================== public pages =====================

        [Theory]
        [InlineData("/")]
        [InlineData("/Shop")]
        [InlineData("/Cart")]
        [InlineData("/Account/Login")]
        [InlineData("/Account/Register")]
        [InlineData("/Home/Privacy")]
        public async Task Public_Pages_Open_For_A_Guest(string url)
        {
            var client = _factory.CreateBrowser();

            var response = await client.GetAsync(url);

            Assert.True(response.StatusCode == HttpStatusCode.OK, url + " returned " + (int)response.StatusCode);
        }

        [Fact]
        public async Task The_Home_Page_Shows_The_Brand_Name()
        {
            var client = _factory.CreateBrowser();

            var html = await client.GetStringAsync("/");

            Assert.Contains(Brand.Name, html);
        }

        // ===================== security headers =====================

        [Fact]
        public async Task Every_Page_Has_The_Security_Headers()
        {
            var client = _factory.CreateBrowser();

            var response = await client.GetAsync("/");

            Assert.True(response.Headers.TryGetValues("X-Content-Type-Options", out var noSniff));
            Assert.Equal("nosniff", noSniff!.Single());

            Assert.True(response.Headers.TryGetValues("X-Frame-Options", out var frame));
            Assert.Equal("DENY", frame!.Single());

            Assert.True(response.Headers.TryGetValues("Referrer-Policy", out var referrer));
            Assert.Equal("strict-origin-when-cross-origin", referrer!.Single());

            Assert.True(response.Headers.Contains("Permissions-Policy"));
        }

        // ===================== who can open what =====================

        [Theory]
        [InlineData("/Orders")]
        [InlineData("/Wishlist")]
        [InlineData("/AdminDashboard")]
        [InlineData("/AdminCategory")]
        [InlineData("/AdminProduct")]
        [InlineData("/AdminShippingZone")]
        [InlineData("/AdminCoupon")]
        [InlineData("/AdminOrder")]
        [InlineData("/AdminReview")]
        [InlineData("/AdminNewsletter")]
        public async Task A_Guest_Is_Sent_To_The_Login_Page(string url)
        {
            var client = _factory.CreateBrowser();

            var response = await client.GetAsync(url);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
        }

        [Theory]
        [MemberData(nameof(AdminPages))]
        public async Task A_Normal_Customer_Cannot_Open_Admin_Pages(string url)
        {
            var client = _factory.CreateBrowser("customer-1", "Customer");

            var response = await client.GetAsync(url);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Account/AccessDenied", response.Headers.Location!.ToString());
        }

        [Fact]
        public async Task An_Admin_Can_Open_The_Admin_Orders_Page()
        {
            var client = _factory.CreateBrowser("admin-1", "Admin");

            var response = await client.GetAsync("/AdminOrder");

            Assert.True(response.StatusCode == HttpStatusCode.OK, "/AdminOrder returned " + (int)response.StatusCode);
        }

        [Fact]
        public async Task An_Admin_Cannot_Use_The_Checkout()
        {
            var client = _factory.CreateBrowser("admin-1", "Admin");

            var response = await client.GetAsync("/Checkout");

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            var location = response.Headers.Location!;
            var path = location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString;

            Assert.Equal("/", path);
        }

        // ===================== a customer sees only his own orders =====================

        private int SeedOrderFor(string ownerId)
        {
            int orderId = 0;

            _factory.UseDatabase(context =>
            {
                var category = new Category();
                category.Name = "Chains";
                category.Description = "Chains";
                category.ImageUrl = "chains.jpg";
                context.Categories.Add(category);
                context.SaveChanges();

                var variant = new ProductVariant();
                variant.Size = "M";
                variant.Color = "Gold";
                variant.StockQuantity = 5;

                var product = new Product();
                product.Name = "Order Test Chain";
                product.Description = "A chain";
                product.Material = "Steel";
                product.Price = 500;
                product.IsActive = true;
                product.CreatedAt = DateTime.Now;
                product.CategoryId = category.Id;
                product.Variants = new List<ProductVariant>();
                product.Variants.Add(variant);
                context.Products.Add(product);
                context.SaveChanges();

                var item = new OrderItem();
                item.ProductId = product.Id;
                item.ProductVariantId = product.Variants[0].Id;
                item.ProductName = product.Name;
                item.Quantity = 1;
                item.UnitPrice = 500;

                var order = new Order();
                order.UserId = ownerId;
                order.OrderDate = DateTime.Now;
                order.Status = OrderStatus.Pending;
                order.PaymentMethod = PaymentMethod.CashOnDelivery;
                order.PaymentStatus = PaymentStatus.Unpaid;
                order.ReceiverName = "Owner Name";
                order.Phone = "01000000000";
                order.Email = "owner@test.com";
                order.Governorate = "Cairo";
                order.City = "Nasr City";
                order.AddressLine = "1 Test Street";
                order.Subtotal = 500;
                order.ShippingFee = 50;
                order.DiscountAmount = 0;
                order.Total = 550;
                order.OrderItems = new List<OrderItem>();
                order.OrderItems.Add(item);
                context.Orders.Add(order);
                context.SaveChanges();

                orderId = order.Id;
            });

            return orderId;
        }

        [Fact]
        public async Task A_Customer_Can_Open_His_Own_Order()
        {
            int orderId = SeedOrderFor("owner-1");
            var client = _factory.CreateBrowser("owner-1", "Customer");

            var response = await client.GetAsync("/Orders/Details/" + orderId);

            Assert.True(response.StatusCode == HttpStatusCode.OK, "own order returned " + (int)response.StatusCode);
        }

        [Fact]
        public async Task A_Customer_Cannot_Open_Another_Customers_Order()
        {
            int orderId = SeedOrderFor("owner-2");
            var client = _factory.CreateBrowser("stranger-2", "Customer");

            var response = await client.GetAsync("/Orders/Details/" + orderId);

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task The_Order_List_Shows_Only_The_Own_Orders()
        {
            int orderId = SeedOrderFor("owner-3");

            var ownerHtml = await _factory.CreateBrowser("owner-3", "Customer").GetStringAsync("/Orders");
            var strangerHtml = await _factory.CreateBrowser("stranger-3", "Customer").GetStringAsync("/Orders");

            Assert.Contains("/Orders/Details/" + orderId, ownerHtml);
            Assert.DoesNotContain("/Orders/Details/" + orderId, strangerHtml);
        }

        // ===================== the anti-forgery token =====================

        [Theory]
        [InlineData("/Cart/Add", null)]
        [InlineData("/Cart/Update", null)]
        [InlineData("/Cart/Remove", null)]
        [InlineData("/Wishlist/Toggle", null)]
        [InlineData("/Account/Logout", null)]
        [InlineData("/Account/Register", null)]
        [InlineData("/Checkout", null)]
        [InlineData("/Reviews/Create", "Customer")]
        [InlineData("/AdminOrder/ChangeStatus", "Admin")]
        public async Task A_Post_Without_The_Token_Is_Refused(string url, string? role)
        {
            string? userId = role != null ? "tester-1" : null;
            var client = _factory.CreateBrowser(userId, role);

            var content = new FormUrlEncodedContent(new Dictionary<string, string> { { "x", "1" } });
            var response = await client.PostAsync(url, content);

            Assert.True(response.StatusCode == HttpStatusCode.BadRequest, url + " returned " + (int)response.StatusCode);
        }

        // ===================== live search =====================

        [Fact]
        public async Task Live_Search_Finds_Active_Products_And_Hides_Inactive_Ones()
        {
            _factory.UseDatabase(context =>
            {
                var category = new Category();
                category.Name = "Rings";
                category.Description = "Rings";
                category.ImageUrl = "rings.jpg";
                context.Categories.Add(category);
                context.SaveChanges();

                var shown = new Product();
                shown.Name = "Zeta Ring";
                shown.Description = "A ring";
                shown.Material = "Steel";
                shown.Price = 300;
                shown.IsActive = true;
                shown.CreatedAt = DateTime.Now;
                shown.CategoryId = category.Id;
                shown.Variants = new List<ProductVariant>();
                shown.Variants.Add(new ProductVariant() { Size = "7", Color = "Gold", StockQuantity = 4 });

                var hidden = new Product();
                hidden.Name = "Zeta Hidden";
                hidden.Description = "A ring";
                hidden.Material = "Steel";
                hidden.Price = 300;
                hidden.IsActive = false;
                hidden.CreatedAt = DateTime.Now;
                hidden.CategoryId = category.Id;
                hidden.Variants = new List<ProductVariant>();
                hidden.Variants.Add(new ProductVariant() { Size = "7", Color = "Gold", StockQuantity = 4 });

                context.Products.Add(shown);
                context.Products.Add(hidden);
                context.SaveChanges();
            });

            var client = _factory.CreateBrowser();

            // the in-memory test database compares letters exactly, so the case matches the name
            var json = await client.GetStringAsync("/Shop/Suggest?term=Zeta");

            Assert.Contains("Zeta Ring", json);
            Assert.DoesNotContain("Zeta Hidden", json);
        }

        [Fact]
        public async Task Live_Search_Returns_Nothing_For_One_Letter()
        {
            var client = _factory.CreateBrowser();

            var json = await client.GetStringAsync("/Shop/Suggest?term=Z");

            Assert.Equal("[]", json.Trim());
        }
    }
}