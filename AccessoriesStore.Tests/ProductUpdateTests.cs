using AccessoriesStore.Data.Services.Implementations;
using AccessoriesStore.Models;
using Xunit;

namespace AccessoriesStore.Tests
{
    public class ProductUpdateTests
    {
        // like the admin edit form: a NEW object with the same id, and no created date
        private static Product MakeEditedProduct(int id, int categoryId)
        {
            var edited = new Product();
            edited.Id = id;
            edited.Name = "New Name";
            edited.Description = "New description";
            edited.Material = "Steel";
            edited.Price = 600;
            edited.IsActive = true;
            edited.CategoryId = categoryId;

            return edited;
        }

        [Fact]
        public async Task Editing_A_Product_Keeps_Its_Created_Date_And_Saves_The_Changes()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var original = db.AddProduct(category, "Old Name", 500, 10, daysOld: 5);

            using (var context = db.NewContext())
            {
                await new ProductService(context).UpdateAsync(MakeEditedProduct(original.Id, category.Id));
            }

            using (var context = db.NewContext())
            {
                var saved = context.Products.Single(p => p.Id == original.Id);

                Assert.Equal("New Name", saved.Name);
                Assert.Equal(600m, saved.Price);
                Assert.True(saved.CreatedAt > DateTime.Now.AddDays(-6));
                Assert.True(saved.CreatedAt < DateTime.Now.AddDays(-4));
            }
        }

        [Fact]
        public async Task A_New_Product_Stays_In_New_Arrivals_After_It_Is_Edited()
        {
            var db = new TestDatabase();
            var category = db.AddCategory("Chains");
            var original = db.AddProduct(category, "Fresh Chain", 500, 10, daysOld: 3);

            using (var context = db.NewContext())
            {
                await new ProductService(context).UpdateAsync(MakeEditedProduct(original.Id, category.Id));
            }

            var newArrivals = await new ProductService(db.NewContext()).GetNewArrivalsAsync(8);

            Assert.Single(newArrivals);
            Assert.Equal(original.Id, newArrivals[0].Id);
        }
    }
}