using System.Net;
using AccessoriesStore.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AccessoriesStore.Tests
{
    // This class has its own website, so the login counters do not mix with the other tests.
    public class LockoutTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public LockoutTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task After_Five_Wrong_Passwords_Even_The_Right_Password_Is_Refused()
        {
            string email = Guid.NewGuid().ToString("N") + "@test.com";

            await _factory.UseServicesAsync(async services =>
            {
                var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

                var user = new ApplicationUser();
                user.FullName = "Lock Me";
                user.Email = email;
                user.UserName = email;

                await userManager.CreateAsync(user, "Good@1234");
            });

            var client = _factory.CreateBrowser();

            for (int i = 1; i <= 5; i++)
            {
                var wrong = new Dictionary<string, string>();
                wrong["Email"] = email;
                wrong["Password"] = "Wrong@" + i;
                wrong["RememberMe"] = "false";

                await FormHelper.PostWithTokenAsync(client, "/Account/Login", "/Account/Login", wrong);
            }

            var right = new Dictionary<string, string>();
            right["Email"] = email;
            right["Password"] = "Good@1234";
            right["RememberMe"] = "false";

            var response = await FormHelper.PostWithTokenAsync(client, "/Account/Login", "/Account/Login", right);
            var html = await response.Content.ReadAsStringAsync();

            // not logged in: the page opens again with the lock message, there is no redirect
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("Too many wrong attempts", html);
        }
    }
}