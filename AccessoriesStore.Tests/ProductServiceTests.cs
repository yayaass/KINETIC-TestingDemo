using AccessoriesStore.Data.Services.Implementations;
using AccessoriesStore.Models;
using Xunit;

namespace AccessoriesStore.Tests
{
    public class ProductServiceTests
    {
        private static ProductService CreateService(TestDatabase db)
        {
            return new ProductService(db.NewContext());
        }

        // ===================== Best Sellers =====================

        [Fact]
        public async Task BestSellers_Show_Only_Products_That_Were_Ordered()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var ordered = db.AddProduct(category, "Ordered Chain", 500, 10);
            db.AddProduct(category, "Lonely Chain", 400, 10);
            db.AddOrder(ordered, 1, OrderStatus.Delivered);

            var result = await CreateService(db).GetBestSellersAsync(8);

            Assert.Single(result);
            Assert.Equal(ordered.Id, result[0].Id);
        }

        [Fact]
        public async Task BestSellers_Are_Sorted_By_The_Quantity_Sold()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var few = db.AddProduct(category, "Few Sold", 500, 10);
            var many = db.AddProduct(category, "Many Sold", 500, 10);
            db.AddOrder(few, 1, OrderStatus.Delivered);
            db.AddOrder(many, 5, OrderStatus.Delivered);

            var result = await CreateService(db).GetBestSellersAsync(8);

            Assert.Equal(2, result.Count);
            Assert.Equal(many.Id, result[0].Id);
            Assert.Equal(few.Id, result[1].Id);
        }

        [Fact]
        public async Task BestSellers_Ignore_Cancelled_Orders()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var cancelledOnly = db.AddProduct(category, "Cancelled Chain", 500, 10);
            var realSale = db.AddProduct(category, "Real Chain", 500, 10);
            db.AddOrder(cancelledOnly, 9, OrderStatus.Cancelled);
            db.AddOrder(realSale, 1, OrderStatus.Pending);

            var result = await CreateService(db).GetBestSellersAsync(8);

            Assert.Single(result);
            Assert.Equal(realSale.Id, result[0].Id);
        }

        [Fact]
        public async Task BestSellers_Do_Not_Show_Inactive_Products()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var hidden = db.AddProduct(category, "Hidden Chain", 500, 10, isActive: false);
            db.AddOrder(hidden, 3, OrderStatus.Delivered);

            var result = await CreateService(db).GetBestSellersAsync(8);

            Assert.Empty(result);
        }

        [Fact]
        public async Task BestSellers_Stop_At_The_Wanted_Count()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var first = db.AddProduct(category, "First", 500, 10);
            var second = db.AddProduct(category, "Second", 500, 10);
            var third = db.AddProduct(category, "Third", 500, 10);
            db.AddOrder(first, 5, OrderStatus.Delivered);
            db.AddOrder(second, 3, OrderStatus.Delivered);
            db.AddOrder(third, 1, OrderStatus.Delivered);

            var result = await CreateService(db).GetBestSellersAsync(2);

            Assert.Equal(2, result.Count);
            Assert.Equal(first.Id, result[0].Id);
            Assert.Equal(second.Id, result[1].Id);
        }

        [Fact]
        public async Task BestSellers_Are_Empty_When_Nothing_Was_Ordered()
        {
            var db = new TestDatabase();
            db.AddProduct(db.AddCategory("Chains"), "Gold Chain", 500, 10);

            var result = await CreateService(db).GetBestSellersAsync(8);

            Assert.Empty(result);
        }

        // ===================== New Arrivals =====================

        [Fact]
        public async Task NewArrivals_Show_Only_The_Last_30_Days()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var fresh = db.AddProduct(category, "Fresh Chain", 500, 10, daysOld: 5);
            db.AddProduct(category, "Old Chain", 500, 10, daysOld: 45);

            var result = await CreateService(db).GetNewArrivalsAsync(8);

            Assert.Single(result);
            Assert.Equal(fresh.Id, result[0].Id);
        }

        [Fact]
        public async Task NewArrivals_Hide_Inactive_Products()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            db.AddProduct(category, "Hidden Chain", 500, 10, isActive: false, daysOld: 1);

            var result = await CreateService(db).GetNewArrivalsAsync(8);

            Assert.Empty(result);
        }

        [Fact]
        public async Task NewArrivals_Show_The_Newest_First()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var older = db.AddProduct(category, "Older", 500, 10, daysOld: 10);
            var newer = db.AddProduct(category, "Newer", 500, 10, daysOld: 2);

            var result = await CreateService(db).GetNewArrivalsAsync(8);

            Assert.Equal(2, result.Count);
            Assert.Equal(newer.Id, result[0].Id);
            Assert.Equal(older.Id, result[1].Id);
        }

        [Fact]
        public async Task NewArrivals_Stop_At_The_Wanted_Count()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            db.AddProduct(category, "One", 500, 10, daysOld: 1);
            db.AddProduct(category, "Two", 500, 10, daysOld: 2);
            db.AddProduct(category, "Three", 500, 10, daysOld: 3);

            var result = await CreateService(db).GetNewArrivalsAsync(2);

            Assert.Equal(2, result.Count);
        }

        // ===================== Shop page filter, search, sort, pages =====================

        [Fact]
        public async Task Filtered_Shows_Only_Active_Products()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var active = db.AddProduct(category, "Active Chain", 500, 10);
            db.AddProduct(category, "Hidden Chain", 500, 10, isActive: false);

            var service = CreateService(db);
            var result = await service.GetFilteredAsync(null, null, null, 1, 12);
            var count = await service.CountFilteredAsync(null, null);

            Assert.Single(result);
            Assert.Equal(active.Id, result[0].Id);
            Assert.Equal(1, count);
        }

        [Fact]
        public async Task Filtered_By_Category_Shows_Only_That_Category()
        {
            var db = new TestDatabase();
            var chains = db.AddCategory("Chains");
            var rings = db.AddCategory("Rings");
            db.AddProduct(chains, "Gold Chain", 500, 10);
            var ring = db.AddProduct(rings, "Gold Ring", 300, 10);

            var result = await CreateService(db).GetFilteredAsync(rings.Id, null, null, 1, 12);

            Assert.Single(result);
            Assert.Equal(ring.Id, result[0].Id);
        }

        [Fact]
        public async Task Filtered_Search_Finds_Products_By_Name()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var gold = db.AddProduct(category, "Gold Chain", 500, 10);
            db.AddProduct(category, "Silver Chain", 500, 10);

            // same letter case as the name: the in-memory test database compares letters exactly,
            // while SQL Server ignores the case
            var result = await CreateService(db).GetFilteredAsync(null, "Gold", null, 1, 12);

            Assert.Single(result);
            Assert.Equal(gold.Id, result[0].Id);
        }

        [Fact]
        public async Task Filtered_Sorts_By_Price_Low_To_High_And_High_To_Low()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var middle = db.AddProduct(category, "Middle", 200, 10);
            var cheap = db.AddProduct(category, "Cheap", 100, 10);
            var expensive = db.AddProduct(category, "Expensive", 300, 10);

            var service = CreateService(db);
            var lowToHigh = await service.GetFilteredAsync(null, null, "price_asc", 1, 12);
            var highToLow = await service.GetFilteredAsync(null, null, "price_desc", 1, 12);

            Assert.Equal(new List<int> { cheap.Id, middle.Id, expensive.Id }, lowToHigh.Select(p => p.Id).ToList());
            Assert.Equal(new List<int> { expensive.Id, middle.Id, cheap.Id }, highToLow.Select(p => p.Id).ToList());
        }

        [Fact]
        public async Task Filtered_Uses_The_Sale_Price_When_Sorting_By_Price()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var normal = db.AddProduct(category, "Normal", 200, 10);
            var onSale = db.AddProduct(category, "OnSale", 500, 10);

            using (var context = db.NewContext())
            {
                var saleProduct = context.Products.Single(p => p.Id == onSale.Id);
                saleProduct.SalePrice = 100;
                context.SaveChanges();
            }

            var result = await CreateService(db).GetFilteredAsync(null, null, "price_asc", 1, 12);

            // the product on sale (100 now) is cheaper than the normal one (200)
            Assert.Equal(onSale.Id, result[0].Id);
            Assert.Equal(normal.Id, result[1].Id);
        }

        [Fact]
        public async Task Filtered_Shows_The_Newest_First_By_Default()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var older = db.AddProduct(category, "Older", 500, 10, daysOld: 9);
            var newer = db.AddProduct(category, "Newer", 500, 10, daysOld: 1);

            var result = await CreateService(db).GetFilteredAsync(null, null, null, 1, 12);

            Assert.Equal(newer.Id, result[0].Id);
            Assert.Equal(older.Id, result[1].Id);
        }

        [Fact]
        public async Task Filtered_Splits_The_Products_Into_Pages()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");

            for (int i = 1; i <= 5; i++)
            {
                db.AddProduct(category, "Chain " + i, 100 * i, 10, daysOld: i);
            }

            var service = CreateService(db);
            var page1 = await service.GetFilteredAsync(null, null, null, 1, 2);
            var page3 = await service.GetFilteredAsync(null, null, null, 3, 2);
            var count = await service.CountFilteredAsync(null, null);

            Assert.Equal(2, page1.Count);
            Assert.Single(page3);
            Assert.Equal(5, count);
        }

        // ===================== Cart suggestions ("You may also like" in the cart) =====================

        [Fact]
        public async Task CartSuggestions_Skip_The_Cart_Sold_Out_And_Inactive_Products()
        {
            var db = new TestDatabase();
            var chains = db.AddCategory("Chains");
            var rings = db.AddCategory("Rings");
            var inCart = db.AddProduct(chains, "In Cart Chain", 500, 10);
            var goodRing = db.AddProduct(rings, "Good Ring", 300, 10);
            var soldOutRing = db.AddProduct(rings, "Sold Out Ring", 300, 0);
            var hiddenRing = db.AddProduct(rings, "Hidden Ring", 300, 10, isActive: false);

            var result = await CreateService(db).GetCartRecommendationsAsync(
                new List<int> { inCart.Id }, new List<int> { chains.Id }, 4);

            var ids = result.Select(p => p.Id).ToList();

            Assert.Contains(goodRing.Id, ids);
            Assert.DoesNotContain(inCart.Id, ids);
            Assert.DoesNotContain(soldOutRing.Id, ids);
            Assert.DoesNotContain(hiddenRing.Id, ids);
        }

        [Fact]
        public async Task CartSuggestions_Show_Other_Categories_First()
        {
            var db = new TestDatabase();
            var chains = db.AddCategory("Chains");
            var rings = db.AddCategory("Rings");
            var inCart = db.AddProduct(chains, "In Cart Chain", 500, 10);
            var anotherChain = db.AddProduct(chains, "Another Chain", 500, 10, daysOld: 1);
            var ring = db.AddProduct(rings, "Ring", 300, 10, daysOld: 20);

            var result = await CreateService(db).GetCartRecommendationsAsync(
                new List<int> { inCart.Id }, new List<int> { chains.Id }, 4);

            Assert.Equal(2, result.Count);
            Assert.Equal(ring.Id, result[0].Id);
            Assert.Equal(anotherChain.Id, result[1].Id);
        }

        [Fact]
        public async Task CartSuggestions_Stop_At_The_Wanted_Count()
        {
            var db = new TestDatabase();
            var chains = db.AddCategory("Chains");
            var rings = db.AddCategory("Rings");
            var inCart = db.AddProduct(chains, "In Cart Chain", 500, 10);

            for (int i = 1; i <= 6; i++)
            {
                db.AddProduct(rings, "Ring " + i, 300, 10, daysOld: i);
            }

            var result = await CreateService(db).GetCartRecommendationsAsync(
                new List<int> { inCart.Id }, new List<int> { chains.Id }, 4);

            Assert.Equal(4, result.Count);
        }

        [Fact]
        public async Task CartSuggestions_Put_The_Most_Sold_First()
        {
            var db = new TestDatabase();
            var chains = db.AddCategory("Chains");
            var rings = db.AddCategory("Rings");
            var inCart = db.AddProduct(chains, "In Cart Chain", 500, 10);
            var quietRing = db.AddProduct(rings, "Quiet Ring", 300, 10, daysOld: 1);
            var popularRing = db.AddProduct(rings, "Popular Ring", 300, 10, daysOld: 30);
            db.AddOrder(popularRing, 4, OrderStatus.Delivered);

            var result = await CreateService(db).GetCartRecommendationsAsync(
                new List<int> { inCart.Id }, new List<int> { chains.Id }, 4);

            Assert.Equal(popularRing.Id, result[0].Id);
            Assert.Equal(quietRing.Id, result[1].Id);
        }

        // ===================== "You may also like" on the product page (2 + 2 mix) =====================

        [Fact]
        public async Task Related_Gives_Two_From_The_Same_Category_And_Two_From_Others()
        {
            var db = new TestDatabase();
            var chains = db.AddCategory("Chains");
            var rings = db.AddCategory("Rings");

            var viewing = db.AddProduct(chains, "Viewing", 500, 10);
            var chain1 = db.AddProduct(chains, "Chain 1", 500, 10, daysOld: 1);
            var chain2 = db.AddProduct(chains, "Chain 2", 500, 10, daysOld: 2);
            var chain3 = db.AddProduct(chains, "Chain 3", 500, 10, daysOld: 3);
            var ring1 = db.AddProduct(rings, "Ring 1", 300, 10, daysOld: 1);
            var ring2 = db.AddProduct(rings, "Ring 2", 300, 10, daysOld: 2);
            var ring3 = db.AddProduct(rings, "Ring 3", 300, 10, daysOld: 3);

            var result = await CreateService(db).GetRelatedAsync(viewing.Id, chains.Id, 4);
            var ids = result.Select(p => p.Id).ToList();

            Assert.Equal(4, ids.Count);
            Assert.Contains(chain1.Id, ids);
            Assert.Contains(chain2.Id, ids);
            Assert.Contains(ring1.Id, ids);
            Assert.Contains(ring2.Id, ids);
            Assert.DoesNotContain(chain3.Id, ids);
            Assert.DoesNotContain(ring3.Id, ids);
            Assert.DoesNotContain(viewing.Id, ids);
        }

        [Fact]
        public async Task Related_Fills_The_Empty_Places_When_The_Category_Is_Small()
        {
            var db = new TestDatabase();
            var chains = db.AddCategory("Chains");
            var rings = db.AddCategory("Rings");

            var viewing = db.AddProduct(chains, "Viewing", 500, 10);
            db.AddProduct(chains, "Only Other Chain", 500, 10, daysOld: 1);

            for (int i = 1; i <= 4; i++)
            {
                db.AddProduct(rings, "Ring " + i, 300, 10, daysOld: i);
            }

            var result = await CreateService(db).GetRelatedAsync(viewing.Id, chains.Id, 4);

            // 1 chain + 3 rings: the places the category could not fill are taken by the others
            Assert.Equal(4, result.Count);
            Assert.DoesNotContain(viewing.Id, result.Select(p => p.Id));
        }

        [Fact]
        public async Task Related_Skips_Sold_Out_And_Inactive_Products()
        {
            var db = new TestDatabase();
            var chains = db.AddCategory("Chains");
            var rings = db.AddCategory("Rings");

            var viewing = db.AddProduct(chains, "Viewing", 500, 10);
            var soldOut = db.AddProduct(chains, "Sold Out Chain", 500, 0);
            var hidden = db.AddProduct(rings, "Hidden Ring", 300, 10, isActive: false);
            var good = db.AddProduct(rings, "Good Ring", 300, 10);

            var result = await CreateService(db).GetRelatedAsync(viewing.Id, chains.Id, 4);
            var ids = result.Select(p => p.Id).ToList();

            Assert.Contains(good.Id, ids);
            Assert.DoesNotContain(soldOut.Id, ids);
            Assert.DoesNotContain(hidden.Id, ids);
        }

        [Fact]
        public async Task Related_Is_Empty_When_The_Store_Has_Only_One_Product()
        {
            var db = new TestDatabase();
            var chains = db.AddCategory("Chains");
            var only = db.AddProduct(chains, "Only Product", 500, 10);

            var result = await CreateService(db).GetRelatedAsync(only.Id, chains.Id, 4);

            Assert.Empty(result);
        }
    }
}