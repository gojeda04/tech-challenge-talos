using System.Net;
using System.Net.Http.Json;
using TalosChallenge.Tests.Infrastructure;
using TalosChallenge.WebApi.Application.CurrencyConversion;

namespace TalosChallenge.Tests.CurrencyConversion
{
    /// <summary>
    /// Tests de integración para el endpoint <c>POST /currency/convert</c>.
    /// </summary>
    public sealed class CurrencyConversionEndpointsTests : IClassFixture<CustomWebApplicationFactory>
    {
        private readonly CustomWebApplicationFactory _factory;

        public CurrencyConversionEndpointsTests(CustomWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Convert_UsdToPyg_ReturnsExpectedAmount()
        {
            var client = _factory.CreateAuthorizedClient();

            var response = await client.PostAsJsonAsync("/currency/convert", new
            {
                fromCurrencyCode = "USD",
                toCurrencyCode = "PYG",
                amount = 100m
            });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var result = await response.Content.ReadFromJsonAsync<CurrencyConversionResponse>();
            Assert.NotNull(result);
            Assert.Equal("USD", result.FromCurrency);
            Assert.Equal("PYG", result.ToCurrency);
            Assert.Equal(100m, result.OriginalAmount);
            Assert.Equal(600000m, result.ConvertedAmount);
        }

        [Fact]
        public async Task Convert_SameCurrency_ReturnsOriginalAmount()
        {
            var client = _factory.CreateAuthorizedClient();

            var response = await client.PostAsJsonAsync("/currency/convert", new
            {
                fromCurrencyCode = "usd",
                toCurrencyCode = "USD",
                amount = 50m
            });

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var result = await response.Content.ReadFromJsonAsync<CurrencyConversionResponse>();
            Assert.NotNull(result);
            Assert.Equal(50m, result.ConvertedAmount);
        }

        [Fact]
        public async Task Convert_NonExistentCurrency_Returns404()
        {
            var client = _factory.CreateAuthorizedClient();

            var response = await client.PostAsJsonAsync("/currency/convert", new
            {
                fromCurrencyCode = "USD",
                toCurrencyCode = "ZZZ",
                amount = 10m
            });

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }

        [Fact]
        public async Task Convert_InvalidAmount_Returns400()
        {
            var client = _factory.CreateAuthorizedClient();

            var response = await client.PostAsJsonAsync("/currency/convert", new
            {
                fromCurrencyCode = "USD",
                toCurrencyCode = "EUR",
                amount = 0m
            });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }
}
