using FluentValidation;
using TalosChallenge.WebApi.Application.Addresses.Commands;
using TalosChallenge.WebApi.Application.Addresses.Queries;
using TalosChallenge.WebApi.Common;

namespace TalosChallenge.WebApi.Endpoints;

/// <summary>
/// Mapea los endpoints REST del módulo de Addresses.
/// </summary>
public static class AddressesEndpoints
{
    public static IEndpointRouteBuilder MapAddressesEndpoints(this IEndpointRouteBuilder app)
    {
        var userAddresses = app.MapGroup("/users/{userId:int}/addresses").WithTags("Addresses");

        userAddresses.MapPost("/", async (
            int userId,
            CreateAddressRequest request,
            IValidator<CreateAddressCommand> validator,
            CreateAddressHandler handler,
            CancellationToken cancellationToken) =>
        {
            var command = new CreateAddressCommand(
                userId,
                request.Street,
                request.City,
                request.Country,
                request.State,
                request.ZipCode,
                request.IsDefault);

            var validation = await validator.ValidateAsync(command, cancellationToken);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var result = await handler.HandleAsync(command, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/addresses/{result.Value!.Id}", result.Value)
                : result.Error!.ToProblem();
        });

        userAddresses.MapGet("/", async (int userId, GetAddressesByUserIdHandler handler, CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetAddressesByUserIdQuery(userId), cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error!.ToProblem();
        });

        var addresses = app.MapGroup("/addresses").WithTags("Addresses");

        addresses.MapPut("/{id:int}", async (
            int id,
            UpdateAddressRequest request,
            IValidator<UpdateAddressCommand> validator,
            UpdateAddressHandler handler,
            CancellationToken cancellationToken) =>
        {
            var command = new UpdateAddressCommand(
                id,
                request.Street,
                request.City,
                request.Country,
                request.State,
                request.ZipCode,
                request.IsDefault);

            var validation = await validator.ValidateAsync(command, cancellationToken);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var result = await handler.HandleAsync(command, cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error!.ToProblem();
        });

        addresses.MapDelete("/{id:int}", async (
            int id,
            DeleteAddressHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new DeleteAddressCommand(id), cancellationToken);
            return result.IsSuccess
                ? Results.NoContent()
                : result.Error!.ToProblem();
        });

        return app;
    }
}
