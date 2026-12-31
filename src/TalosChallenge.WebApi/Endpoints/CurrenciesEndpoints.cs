using TalosChallenge.WebApi.Application.Currencies;
using TalosChallenge.WebApi.Application.Currencies.Commands;
using TalosChallenge.WebApi.Application.Currencies.Queries;
using TalosChallenge.WebApi.Application.Common;

namespace TalosChallenge.WebApi.Endpoints;

/// <summary>
/// Mapea los endpoints REST del módulo de Currencies.
/// </summary>
public static class CurrenciesEndpoints
{
    public static IEndpointRouteBuilder MapCurrenciesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/currencies").WithTags("Currencies");

        group.MapGet("/", async (GetCurrenciesHandler handler, CancellationToken ct) =>
        {
            var currencies = await handler.HandleAsync(ct);
            return Results.Ok(currencies);
        })
        .WithName("GetCurrencies")
        .Produces<IReadOnlyList<CurrencyResponse>>()
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/", async (
            CreateCurrencyCommand command,
            CreateCurrencyHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(command, ct);

            return result.IsSuccess
                ? Results.Created($"/currencies/{result.Value!.Id}", result.Value)
                : result.Error!.ToProblem();
        })
        .AddEndpointFilter<ValidationFilter<CreateCurrencyCommand>>()
        .WithName("CreateCurrency")
        .Produces<CurrencyResponse>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
