using System.Net;
using AccessoriesStore.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AccessoriesStore.Tests
{
    public class AccountSecurityTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public AccountSecurityTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private async Task<string> CreateUserAsync(string password)
        {
            string email = Guid.NewGuid().ToString("N") + "@test.com";

            await _factory.UseServicesAsync(async services =>
            {
                var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

                var user = new ApplicationUser();
                user.FullName = "Test User";
                user.Email = email;
                user.UserName = email;

                await userManager.CreateAsync(user, password);
            });

            return email;
        }

        [Theory]
        [InlineData("abc12", false)]       // too short
        [InlineData("abcdefgh", false)]    // no digit
        [InlineData("12345678", false)]    // no small letter
        [InlineData("abcd1234", true)]     // good
        [InlineData("Good@1234", true)]    // good
        public async Task Weak_Passwords_Are_Refused_And_Good_Ones_Are_Accepted(string password, bool shouldWork)
        {
            bool succeeded = false;

            await _factory.UseServicesAsync(async services =>
            {
                var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

                var user = new ApplicationUser();
                user.FullName = "Test User";
                user.Email = Guid.NewGuid().ToString("N") + "@test.com";
                user.UserName = user.Email;

                var result = await userManager.CreateAsync(user, password);
                succeeded = result.Succeeded;
            });

            Assert.Equal(shouldWork, succeeded);
        }

        [Fact]
        public async Task A_Correct_Login_Works_And_Sets_The_Login_Cookie()
        {
            string email = await CreateUserAsync("Good@1234");
            var client = _factory.CreateBrowser();

            var fields = new Dictionary<string, string>();
            fields["Email"] = email;
            fields["Password"] = "Good@1234";
            fields["RememberMe"] = "false";

            var response = await FormHelper.PostWithTokenAsync(client, "/Account/Login", "/Account/Login", fields);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

            var location = response.Headers.Location!;
            var path = location.IsAbsoluteUri ? location.AbsolutePath : location.OriginalString;
            Assert.Equal("/", path);

            Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));
            Assert.Contains(cookies!, c => c.StartsWith(".AspNetCore.Identity.Application"));
        }

        [Fact]
        public async Task A_Wrong_Password_And_An_Unknown_Email_Get_The_Same_General_Message()
        {
            string email = await CreateUserAsync("Good@1234");
            var client = _factory.CreateBrowser();

            var wrongPassword = new Dictionary<string, string>();
            wrongPassword["Email"] = email;
            wrongPassword["Password"] = "Wrong@9999";
            wrongPassword["RememberMe"] = "false";

            var unknownEmail = new Dictionary<string, string>();
            unknownEmail["Email"] = "nobody@test.com";
            unknownEmail["Password"] = "Wrong@9999";
            unknownEmail["RememberMe"] = "false";

            var first = await FormHelper.PostWithTokenAsync(client, "/Account/Login", "/Account/Login", wrongPassword);
            var second = await FormHelper.PostWithTokenAsync(client, "/Account/Login", "/Account/Login", unknownEmail);

            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
            Assert.Equal(HttpStatusCode.OK, second.StatusCode);
            Assert.Contains("Invalid email or password.", await first.Content.ReadAsStringAsync());
            Assert.Contains("Invalid email or password.", await second.Content.ReadAsStringAsync());
        }
    }
}