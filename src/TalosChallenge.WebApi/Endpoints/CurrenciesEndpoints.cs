
using FluentValidation;
using TalosChallenge.WebApi.Application.Currencies.Commands;
using TalosChallenge.WebApi.Application.Currencies.Queries;
using TalosChallenge.WebApi.Common;

namespace TalosChallenge.WebApi.Endpoints;

public static class CurrenciesEndpoints
{
    public static IEndpointRouteBuilder MapCurrenciesEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/currencies").WithTags("Currencies");

        group.MapGet("/", async (GetCurrenciesHandler handler, CancellationToken cancellationToken) =>
        {
            var currencies = await handler.HandleAsync(cancellationToken);
            return Results.Ok(currencies);
        });

        group.MapPost("/", async (
            CreateCurrencyCommand command,
            IValidator<CreateCurrencyCommand> validator,
            CreateCurrencyHandler handler,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(command, cancellationToken);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var result = await handler.HandleAsync(command, cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/currencies/{result.Value!.Id}", result.Value)
                : result.Error!.ToProblem();
        });

        return app;
    }
}
