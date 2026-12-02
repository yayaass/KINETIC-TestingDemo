using System.Net;
using System.Text;
using AccessoriesStore.Models;
using Xunit;

namespace AccessoriesStore.Tests
{
    // These tests send BAD uploads to the real upload page of the test website.
    // The website must refuse every one of them and save nothing.
    public class ImageUploadTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public ImageUploadTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private static byte[] FakeJpeg(int totalLength)
        {
            var bytes = new byte[totalLength];
            bytes[0] = 0xFF;
            bytes[1] = 0xD8;
            bytes[2] = 0xFF;
            bytes[3] = 0xE0;

            return bytes;
        }

        private int SeedProduct()
        {
            int productId = 0;

            _factory.UseDatabase(context =>
            {
                var category = new Category();
                category.Name = "Chains";
                category.Description = "Chains";
                category.ImageUrl = "chains.jpg";
                context.Categories.Add(category);
                context.SaveChanges();

                var product = new Product();
                product.Name = "Upload Test Chain";
                product.Description = "A chain";
                product.Material = "Steel";
                product.Price = 500;
                product.IsActive = true;
                product.CreatedAt = DateTime.Now;
                product.CategoryId = category.Id;
                product.Variants = new List<ProductVariant>();
                product.Variants.Add(new ProductVariant() { Size = "M", Color = "Gold", StockQuantity = 5 });
                context.Products.Add(product);
                context.SaveChanges();

                productId = product.Id;
            });

            return productId;
        }

        private int CountImages()
        {
            int count = 0;

            _factory.UseDatabase(context =>
            {
                count = context.ProductImages.Count();
            });

            return count;
        }

        private async Task<HttpResponseMessage> UploadAsync(int productId, List<UploadFile> files)
        {
            // safety: the test website must save into a temporary folder, never into the real wwwroot
            Assert.Contains("kinetic-tests-", _factory.WebRootPath);

            var client = _factory.CreateBrowser("admin-1", "Admin");

            var fields = new Dictionary<string, string>();
            fields["productId"] = productId.ToString();
            fields["isLifestyle"] = "false";

            return await FormHelper.PostMultipartWithTokenAsync(
                client, "/AdminProductImage?productId=" + productId, "/AdminProductImage/Upload", fields, files);
        }

        private static UploadFile MakeFile(string fileName, byte[] bytes)
        {
            var file = new UploadFile();
            file.FieldName = "files";
            file.FileName = fileName;
            file.Bytes = bytes;

            return file;
        }

        [Fact]
        public async Task Text_Disguised_As_A_Photo_Is_Refused_And_Nothing_Is_Saved()
        {
            int productId = SeedProduct();
            var evil = Encoding.UTF8.GetBytes("<html><script>alert(1)</script></html>");

            var response = await UploadAsync(productId, new List<UploadFile> { MakeFile("evil.jpg", evil) });

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(0, CountImages());
        }

        [Theory]
        [InlineData("shell.php")]
        [InlineData("vector.svg")]
        [InlineData("program.exe")]
        public async Task A_Wrong_File_Type_Is_Refused_And_Nothing_Is_Saved(string fileName)
        {
            int productId = SeedProduct();

            var response = await UploadAsync(productId, new List<UploadFile> { MakeFile(fileName, FakeJpeg(100)) });

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(0, CountImages());
        }

        [Fact]
        public async Task Too_Many_Photos_At_Once_Are_Refused_And_Nothing_Is_Saved()
        {
            int productId = SeedProduct();
            var files = new List<UploadFile>();

            for (int i = 1; i <= 7; i++)
            {
                files.Add(MakeFile("photo" + i + ".jpg", FakeJpeg(100)));
            }

            var response = await UploadAsync(productId, files);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(0, CountImages());
        }

        [Fact]
        public async Task A_Photo_Over_5_MB_Is_Refused_And_Nothing_Is_Saved()
        {
            int productId = SeedProduct();
            var big = FakeJpeg(5 * 1024 * 1024 + 1);

            var response = await UploadAsync(productId, new List<UploadFile> { MakeFile("big.jpg", big) });

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(0, CountImages());
        }

        [Fact]
        public async Task A_Normal_Customer_Cannot_Upload()
        {
            var client = _factory.CreateBrowser("customer-1", "Customer");

            var content = new FormUrlEncodedContent(new Dictionary<string, string> { { "productId", "1" } });
            var response = await client.PostAsync("/AdminProductImage/Upload", content);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Account/AccessDenied", response.Headers.Location!.ToString());
        }

        [Fact]
        public async Task A_Guest_Cannot_Upload()
        {
            var client = _factory.CreateBrowser();

            var content = new FormUrlEncodedContent(new Dictionary<string, string> { { "productId", "1" } });
            var response = await client.PostAsync("/AdminProductImage/Upload", content);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Contains("/Account/Login", response.Headers.Location!.ToString());
        }
    }
}