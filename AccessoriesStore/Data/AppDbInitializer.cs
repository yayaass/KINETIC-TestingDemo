using AccessoriesStore.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;

namespace AccessoriesStore.Data
{
    public class AppDbInitializer
    {
        public static void Seed(IApplicationBuilder applicationBuilder)
        {
            using (var serviceScope = applicationBuilder.ApplicationServices.CreateScope())
            {
                var context = serviceScope.ServiceProvider.GetService<AppDbContext>();

                // we use migrations, so apply any pending migration (NOT EnsureCreated)
                context.Database.Migrate();

                // ===================== Categories =====================
                if (!context.Categories.Any())
                {
                    context.Categories.AddRange(new List<Category>()
                    {
                        new Category() { Name = "Bracelets", Description = "Handcrafted bracelets", ImageUrl = "bracelets.jpg" },
                        new Category() { Name = "Chains", Description = "Chains for every style", ImageUrl = "chains.jpg" },
                        new Category() { Name = "Necklaces", Description = "Necklaces and pendants", ImageUrl = "necklaces.jpg" },
                        new Category() { Name = "Rings", Description = "Rings in all sizes", ImageUrl = "rings.jpg" },
                        new Category() { Name = "Belts", Description = "Leather belts", ImageUrl = "belts.jpg" },
                        new Category() { Name = "Wallets", Description = "Wallets and card holders", ImageUrl = "wallets.jpg" },
                        new Category() { Name = "Keychains", Description = "Keychains and charms", ImageUrl = "keychains.jpg" },
                    });
                    context.SaveChanges();
                }

                // ===================== Shipping Zones =====================
                // fees are placeholders, change them to your real prices
                if (!context.ShippingZones.Any())
                {
                    context.ShippingZones.AddRange(new List<ShippingZone>()
                    {
                        new ShippingZone() { Governorate = "Cairo", Fee = 50, EstimatedDeliveryDays = 2, IsActive = true },
                        new ShippingZone() { Governorate = "Giza", Fee = 50, EstimatedDeliveryDays = 2, IsActive = true },
                        new ShippingZone() { Governorate = "Alexandria", Fee = 60, EstimatedDeliveryDays = 3, IsActive = true },
                        new ShippingZone() { Governorate = "Qalyubia", Fee = 55, EstimatedDeliveryDays = 2, IsActive = true },
                        new ShippingZone() { Governorate = "Port Said", Fee = 65, EstimatedDeliveryDays = 3, IsActive = true },
                        new ShippingZone() { Governorate = "Suez", Fee = 65, EstimatedDeliveryDays = 3, IsActive = true },
                        new ShippingZone() { Governorate = "Ismailia", Fee = 65, EstimatedDeliveryDays = 3, IsActive = true },
                        new ShippingZone() { Governorate = "Damietta", Fee = 65, EstimatedDeliveryDays = 3, IsActive = true },
                        new ShippingZone() { Governorate = "Dakahlia", Fee = 65, EstimatedDeliveryDays = 3, IsActive = true },
                        new ShippingZone() { Governorate = "Sharqia", Fee = 65, EstimatedDeliveryDays = 3, IsActive = true },
                        new ShippingZone() { Governorate = "Gharbia", Fee = 65, EstimatedDeliveryDays = 3, IsActive = true },
                        new ShippingZone() { Governorate = "Monufia", Fee = 65, EstimatedDeliveryDays = 3, IsActive = true },
                        new ShippingZone() { Governorate = "Kafr El Sheikh", Fee = 70, EstimatedDeliveryDays = 3, IsActive = true },
                        new ShippingZone() { Governorate = "Beheira", Fee = 70, EstimatedDeliveryDays = 3, IsActive = true },
                        new ShippingZone() { Governorate = "Fayoum", Fee = 70, EstimatedDeliveryDays = 3, IsActive = true },
                        new ShippingZone() { Governorate = "Beni Suef", Fee = 75, EstimatedDeliveryDays = 4, IsActive = true },
                        new ShippingZone() { Governorate = "Minya", Fee = 80, EstimatedDeliveryDays = 4, IsActive = true },
                        new ShippingZone() { Governorate = "Assiut", Fee = 85, EstimatedDeliveryDays = 4, IsActive = true },
                        new ShippingZone() { Governorate = "Sohag", Fee = 90, EstimatedDeliveryDays = 5, IsActive = true },
                        new ShippingZone() { Governorate = "Qena", Fee = 90, EstimatedDeliveryDays = 5, IsActive = true },
                        new ShippingZone() { Governorate = "Luxor", Fee = 95, EstimatedDeliveryDays = 5, IsActive = true },
                        new ShippingZone() { Governorate = "Aswan", Fee = 95, EstimatedDeliveryDays = 5, IsActive = true },
                        new ShippingZone() { Governorate = "Red Sea", Fee = 100, EstimatedDeliveryDays = 5, IsActive = true },
                        new ShippingZone() { Governorate = "New Valley", Fee = 110, EstimatedDeliveryDays = 6, IsActive = true },
                        new ShippingZone() { Governorate = "Matrouh", Fee = 100, EstimatedDeliveryDays = 5, IsActive = true },
                        new ShippingZone() { Governorate = "North Sinai", Fee = 100, EstimatedDeliveryDays = 5, IsActive = true },
                        new ShippingZone() { Governorate = "South Sinai", Fee = 100, EstimatedDeliveryDays = 5, IsActive = true },
                    });
                    context.SaveChanges();
                }

                // ===================== Products (+ images + variants) =====================
                if (!context.Products.Any())
                {
                    // we get the category objects, so we don't depend on hard-coded IDs
                    var bracelets = context.Categories.First(c => c.Name == "Bracelets");
                    var rings = context.Categories.First(c => c.Name == "Rings");
                    var belts = context.Categories.First(c => c.Name == "Belts");
                    var keychains = context.Categories.First(c => c.Name == "Keychains");

                    context.Products.AddRange(new List<Product>()
                    {
                        new Product()
                        {
                            Name = "Silver Chain Bracelet",
                            Description = "A classic silver chain bracelet for everyday wear.",
                            Material = "Stainless Steel",
                            Price = 350,
                            IsBestSeller = true,
                            IsNewArrival = false,
                            IsActive = true,
                            CreatedAt = DateTime.Now,
                            Category = bracelets,
                            Images = new List<ProductImage>()
                            {
                                new ProductImage() { ImageUrl = "bracelet1-main.jpg", IsMain = true, IsLifestyle = false, DisplayOrder = 1 },
                                new ProductImage() { ImageUrl = "bracelet1-model.jpg", IsMain = false, IsLifestyle = true, DisplayOrder = 2 },
                            },
                            Variants = new List<ProductVariant>()
                            {
                                new ProductVariant() { Size = "Small", Color = "Silver", StockQuantity = 10 },
                                new ProductVariant() { Size = "Large", Color = "Silver", StockQuantity = 8 },
                            }
                        },
                        new Product()
                        {
                            Name = "Gold Signet Ring",
                            Description = "A bold signet ring with a gold finish.",
                            Material = "Gold Plated",
                            Price = 900,
                            SalePrice = 750,
                            IsBestSeller = true,
                            IsNewArrival = true,
                            IsActive = true,
                            CreatedAt = DateTime.Now,
                            Category = rings,
                            Images = new List<ProductImage>()
                            {
                                new ProductImage() { ImageUrl = "ring1-main.jpg", IsMain = true, IsLifestyle = false, DisplayOrder = 1 },
                                new ProductImage() { ImageUrl = "ring1-closeup.jpg", IsMain = false, IsLifestyle = false, DisplayOrder = 2 },
                                new ProductImage() { ImageUrl = "ring1-model.jpg", IsMain = false, IsLifestyle = true, DisplayOrder = 3 },
                            },
                            Variants = new List<ProductVariant>()
                            {
                                new ProductVariant() { Size = "7", Color = "Gold", StockQuantity = 5 },
                                new ProductVariant() { Size = "8", Color = "Gold", StockQuantity = 0 },
                                new ProductVariant() { Size = "9", Color = "Gold", StockQuantity = 3 },
                            }
                        },
                        new Product()
                        {
                            Name = "Classic Leather Belt",
                            Description = "A genuine leather belt with a metal buckle.",
                            Material = "Leather",
                            Price = 500,
                            IsBestSeller = false,
                            IsNewArrival = true,
                            IsActive = true,
                            CreatedAt = DateTime.Now,
                            Category = belts,
                            Images = new List<ProductImage>()
                            {
                                new ProductImage() { ImageUrl = "belt1-main.jpg", IsMain = true, IsLifestyle = false, DisplayOrder = 1 },
                            },
                            Variants = new List<ProductVariant>()
                            {
                                new ProductVariant() { Size = "90 cm", Color = "Black", StockQuantity = 6 },
                                new ProductVariant() { Size = "100 cm", Color = "Black", StockQuantity = 6 },
                                new ProductVariant() { Size = "110 cm", Color = "Brown", StockQuantity = 4 },
                            }
                        },
                        new Product()
                        {
                            Name = "Metal Keychain",
                            Description = "A simple metal keychain with our brand logo.",
                            Material = "Metal",
                            Price = 80,
                            IsBestSeller = true,
                            IsNewArrival = false,
                            IsActive = true,
                            CreatedAt = DateTime.Now,
                            Category = keychains,
                            Images = new List<ProductImage>()
                            {
                                new ProductImage() { ImageUrl = "keychain1-main.jpg", IsMain = true, IsLifestyle = false, DisplayOrder = 1 },
                            },
                            Variants = new List<ProductVariant>()
                            {
                                // no size/color: one variant that only holds the stock
                                new ProductVariant() { StockQuantity = 25 },
                            }
                        },
                    });
                    context.SaveChanges();
                }
            }
        }
        public static async Task SeedUsersAndRolesAsync(IApplicationBuilder applicationBuilder)
        {
            using (var serviceScope = applicationBuilder.ApplicationServices.CreateScope())
            {
                var roleManager = serviceScope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                var userManager = serviceScope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
                var configuration = serviceScope.ServiceProvider.GetRequiredService<IConfiguration>();

                // ===================== Roles =====================
                if (!await roleManager.RoleExistsAsync("Admin"))
                {
                    await roleManager.CreateAsync(new IdentityRole("Admin"));
                }

                if (!await roleManager.RoleExistsAsync("Customer"))
                {
                    await roleManager.CreateAsync(new IdentityRole("Customer"));
                }

                // ===================== First admin user =====================
                // the email and the password come from User Secrets, never from the code
                var adminEmail = configuration["Seed:AdminEmail"];
                var adminPassword = configuration["Seed:AdminPassword"];

                if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
                {
                    Console.WriteLine("Seed:AdminEmail or Seed:AdminPassword is missing in User Secrets. No admin account was created or changed.");
                    return;
                }

                var adminUser = await userManager.FindByEmailAsync(adminEmail);

                if (adminUser == null)
                {
                    var newAdmin = new ApplicationUser();
                    newAdmin.FullName = "Store Admin";
                    newAdmin.UserName = adminEmail;
                    newAdmin.Email = adminEmail;
                    newAdmin.EmailConfirmed = true;

                    var result = await userManager.CreateAsync(newAdmin, adminPassword);

                    if (result.Succeeded)
                    {
                        await userManager.AddToRoleAsync(newAdmin, "Admin");
                    }
                    else
                    {
                        Console.WriteLine("The admin account could not be created: " + string.Join(" ", result.Errors.Select(e => e.Description)));
                    }
                }
                else if (!await userManager.CheckPasswordAsync(adminUser, adminPassword))
                {
                    // the admin password always follows the secret, so the old password written in the code stops working
                    var token = await userManager.GeneratePasswordResetTokenAsync(adminUser);
                    var resetResult = await userManager.ResetPasswordAsync(adminUser, token, adminPassword);

                    if (!resetResult.Succeeded)
                    {
                        Console.WriteLine("The admin password could not be changed: " + string.Join(" ", resetResult.Errors.Select(e => e.Description)));
                    }
                }
            }
        }
    }
}