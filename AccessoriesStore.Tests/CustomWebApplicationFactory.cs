using AccessoriesStore.Data;
using AccessoriesStore.Data.Services.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AccessoriesStore.Tests
{
    // Starts your whole website inside the test, with:
    //  - a temporary database in memory (never your real SQL Server)
    //  - a temporary web root folder (uploads never touch your real wwwroot)
    //  - a fake email service
    //  - a fake login (two headers say who is calling)
    public class CustomWebApplicationFactory : WebApplicationFactory<AccessoriesStore.Program>
    {
        private readonly string _databaseName = Guid.NewGuid().ToString();
        private readonly string _webRoot = Path.Combine(Path.GetTempPath(), "kinetic-tests-" + Guid.NewGuid().ToString("N"));

        public FakeEmailService Emails { get; } = new FakeEmailService();

        // the folder the test website uses as its wwwroot
        public string WebRootPath
        {
            get
            {
                return Services.GetRequiredService<IWebHostEnvironment>().WebRootPath;
            }
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            Directory.CreateDirectory(_webRoot);
            builder.UseWebRoot(_webRoot);

            builder.ConfigureTestServices(services =>
            {
                // 1) database: remove the SQL Server setup, use a temporary one in memory
                var oldSetup = services.Where(d =>
                    d.ServiceType == typeof(DbContextOptions<AppDbContext>) ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    (d.ServiceType.IsGenericType &&
                     d.ServiceType.Name.StartsWith("IDbContextOptionsConfiguration") &&
                     d.ServiceType.GetGenericArguments()[0] == typeof(AppDbContext))).ToList();

                foreach (var descriptor in oldSetup)
                {
                    services.Remove(descriptor);
                }

                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_databaseName));

                // 2) email: nothing is really sent
                services.RemoveAll<IEmailService>();
                services.AddSingleton<IEmailService>(Emails);

                // 3) login: the test says who it is with headers
                services.AddAuthentication().AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", options => { });
                services.Configure<AuthenticationOptions>(options =>
                {
                    options.DefaultAuthenticateScheme = "Test";
                });
            });
        }

        // a "browser" for the tests. No user = a guest.
        public HttpClient CreateBrowser(string? userId = null, string? role = null)
        {
            var options = new WebApplicationFactoryClientOptions();
            options.AllowAutoRedirect = false;
            options.BaseAddress = new Uri("https://localhost");

            var client = CreateClient(options);

            if (userId != null)
            {
                client.DefaultRequestHeaders.Add("X-Test-User", userId);
            }

            if (role != null)
            {
                client.DefaultRequestHeaders.Add("X-Test-Role", role);
            }

            return client;
        }

        // put test data into the temporary database
        public void UseDatabase(Action<AppDbContext> work)
        {
            using (var scope = Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                work(context);
            }
        }

        // run code that needs the website's services (for example creating a user)
        public async Task UseServicesAsync(Func<IServiceProvider, Task> work)
        {
            using (var scope = Services.CreateScope())
            {
                await work(scope.ServiceProvider);
            }
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);

            if (disposing && Directory.Exists(_webRoot))
            {
                try
                {
                    Directory.Delete(_webRoot, true);
                }
                catch
                {
                    // a temporary folder: if it cannot be deleted now, the system cleans it later
                }
            }
        }
    }
}