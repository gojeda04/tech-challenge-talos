using System.Net;
using System.Net.Http.Json;
using TalosChallenge.Tests.Infrastructure;
using TalosChallenge.WebApi.Application.Currencies;

namespace TalosChallenge.Tests.Currencies
{
    public sealed class CurrenciesEndpointsTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public CurrenciesEndpointsTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task GetCurrencies_ReturnsSeededCurrencies()
        {
            var client = _factory.CreateAuthorizedClient();

            var response = await client.GetAsync("/currencies");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var list = await response.Content.ReadFromJsonAsync<List<CurrencyResponse>>();
            Assert.NotNull(list);
            Assert.Contains(list, c => c.Code == "PYG");
            Assert.Contains(list, c => c.Code == "USD");
        }

        [Fact]
        public async Task CreateCurrency_ValidPayload_Returns201()
        {
            var client = _factory.CreateAuthorizedClient();

            var response = await client.PostAsJsonAsync("/currencies", new
            {
                code = "gbp",
                name = "Libra Esterlina",
                rateToBase = 7600m
            });

            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var created = await response.Content.ReadFromJsonAsync<CurrencyResponse>();
            Assert.NotNull(created);
            Assert.Equal("GBP", created.Code);
            Assert.Equal(7600m, created.RateToBase);
        }

        [Fact]
        public async Task CreateCurrency_DuplicateCode_Returns409()
        {
            var client = _factory.CreateAuthorizedClient();

            var response = await client.PostAsJsonAsync("/currencies", new
            {
                code = "usd",
                name = "Dólar Duplicado",
                rateToBase = 6000m
            });

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        [Fact]
        public async Task CreateCurrency_InvalidPayload_Returns400()
        {
            var client = _factory.CreateAuthorizedClient();

            var response = await client.PostAsJsonAsync("/currencies", new
            {
                code = "TOOLONG",
                name = "",
                rateToBase = 0m
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }
}
