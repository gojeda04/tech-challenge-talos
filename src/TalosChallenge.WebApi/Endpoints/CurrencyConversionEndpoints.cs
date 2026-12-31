using TalosChallenge.WebApi.Application.CurrencyConversion;
using TalosChallenge.WebApi.Application.CurrencyConversion.Commands;
using TalosChallenge.WebApi.Application.Common;

namespace TalosChallenge.WebApi.Endpoints
{
    public static class CurrencyConversionEndpoints
    {
        public static IEndpointRouteBuilder MapCurrencyConversionEndpoints(this IEndpointRouteBuilder app)
        {
            app.MapPost("/currency/convert", async (ConvertCurrencyQuery query, ConvertCurrencyHandler handler, CancellationToken ct) =>
                await handler.Handle(query, ct) is { } result
                    ? Results.Ok(result)
                    : Results.Problem(
                        title: "Moneda no encontrada",
                        detail: "Una o ambas monedas no existen.",
                        statusCode: StatusCodes.Status404NotFound))
                .AddEndpointFilter<ValidationFilter<ConvertCurrencyQuery>>()
                .WithName("ConvertCurrency")
                .WithTags("Currency")
                .Produces<CurrencyConversionResponse>()
                .ProducesValidationProblem()
                .ProducesProblem(StatusCodes.Status401Unauthorized)
                .ProducesProblem(StatusCodes.Status404NotFound);

            return app;
        }
    }
}
