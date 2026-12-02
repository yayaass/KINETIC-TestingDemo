using AccessoriesStore.Data;
using AccessoriesStore.Data.Services.Implementations;
using AccessoriesStore.Data.Services.Interfaces;
using AccessoriesStore.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

namespace AccessoriesStore
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // cookies are "Secure" (only sent over https) when the site is online.
            // On your own PC (Development) they stay normal, so login still works.
            var cookieSecurePolicy = builder.Environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;

            // 1) MVC (+ the nullable validation fix)
            builder.Services.AddControllersWithViews(options =>
            {
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;

                // every POST must carry the anti-forgery token (cart, wishlist, reviews, account, admin...)
                options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            });

            builder.Services.AddAntiforgery(options =>
            {
                options.Cookie.SecurePolicy = cookieSecurePolicy;
            });

            // 2) DbContext
            builder.Services.AddDbContext<AppDbContext>(option =>
                option.UseSqlServer(builder.Configuration.GetConnectionString("conString")));

            // 3) Identity: users (ApplicationUser) + roles, stored through AppDbContext
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                // password rules
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                // lock the account after 5 wrong passwords
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);

                options.User.RequireUniqueEmail = true;
            })
 .AddEntityFrameworkStores<AppDbContext>()
 .AddDefaultTokenProviders();

            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/AccessDenied";
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = cookieSecurePolicy;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromDays(14);
                options.SlidingExpiration = true;
            });

            // rate limiting: stops one computer from hammering login, register, newsletter, checkout or reviews
            builder.Services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                options.OnRejected = async (context, token) =>
                {
                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    await context.HttpContext.Response.WriteAsync("Too many requests. Please wait a minute and try again.", token);
                };

                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                {
                    string ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                    string path = context.Request.Path.Value ?? "";

                    // files like images, css and js are never limited
                    if (Path.HasExtension(path))
                    {
                        return RateLimitPartition.GetNoLimiter("files");
                    }

                    bool isPost = HttpMethods.IsPost(context.Request.Method);

                    bool sensitive = isPost && (
                        path.StartsWith("/Account/Login", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/Account/Register", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/Newsletter", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/Checkout", StringComparison.OrdinalIgnoreCase) ||
                        path.StartsWith("/Reviews", StringComparison.OrdinalIgnoreCase));

                    if (sensitive)
                    {
                        return RateLimitPartition.GetFixedWindowLimiter("sensitive:" + ip, _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = 10,
                            Window = TimeSpan.FromMinutes(1),
                            QueueLimit = 0
                        });
                    }

                    return RateLimitPartition.GetFixedWindowLimiter("general:" + ip, _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 600,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    });
                });
            });

            // 4) Services (one line per service)
            builder.Services.AddScoped<ICategoryService, CategoryService>();
            builder.Services.AddScoped<IProductService, ProductService>();
            builder.Services.AddScoped<IProductImageService, ProductImageService>();
            builder.Services.AddScoped<IProductVariantService, ProductVariantService>();
            builder.Services.AddScoped<IShippingZoneService, ShippingZoneService>();
            builder.Services.AddScoped<ICouponService, CouponService>();
            builder.Services.AddScoped<ICartService, CartService>();
            builder.Services.AddScoped<IOrderService, OrderService>();
            builder.Services.AddScoped<IWishlistService, WishlistService>();
            builder.Services.AddScoped<IReviewService, ReviewService>();
            builder.Services.AddScoped<INewsletterService, NewsletterService>();
            builder.Services.AddScoped<IDashboardService, DashboardService>();
            builder.Services.AddScoped<IPaymentService, FakePaymentService>();
            builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
            builder.Services.AddSingleton<IEmailService, EmailService>();
            var app = builder.Build();

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            // security headers on every response
            app.Use(async (context, next) =>
            {
                context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                context.Response.Headers["X-Frame-Options"] = "DENY";
                context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
                context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";

                await next();
            });

            app.UseHttpsRedirection();

            // serves files that are uploaded while the site is running (admin product photos)
            // UNDO: delete this one line
            app.UseStaticFiles();

            app.UseRouting();

            app.UseRateLimiter();

            // order matters: Authentication (who are you?) BEFORE Authorization (what can you do?)
            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}")
                .WithStaticAssets();

            // 5) Seed data (skipped when the automatic tests start the site)
            if (!app.Environment.IsEnvironment("Testing"))
            {
                AppDbInitializer.Seed(app);
                AppDbInitializer.SeedUsersAndRolesAsync(app).GetAwaiter().GetResult();
            }

            app.Run();
        }
    }
}