using System.Net;
using Xunit;

namespace AccessoriesStore.Tests
{
    // This class has its own website, so the counters do not mix with the other tests.
    public class RateLimitTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public RateLimitTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Too_Many_Login_Attempts_Are_Blocked_After_Ten()
        {
            var client = _factory.CreateBrowser();
            var statuses = new List<int>();

            for (int i = 1; i <= 12; i++)
            {
                var content = new FormUrlEncodedContent(new Dictionary<string, string> { { "x", "1" } });
                var response = await client.PostAsync("/Account/Login", content);
                statuses.Add((int)response.StatusCode);
            }

            // the first ten get through to the token check (400), the next ones are blocked (429)
            for (int i = 0; i < 10; i++)
            {
                Assert.Equal(400, statuses[i]);
            }

            Assert.Equal(429, statuses[10]);
            Assert.Equal(429, statuses[11]);
        }

        [Fact]
        public async Task Normal_Browsing_Is_Never_Blocked()
        {
            var client = _factory.CreateBrowser();

            for (int i = 1; i <= 40; i++)
            {
                var response = await client.GetAsync("/Home/Privacy");

                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            }
        }
    }
}