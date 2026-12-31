using FluentValidation;
using TalosChallenge.WebApi.Application.Addresses;
using TalosChallenge.WebApi.Application.Addresses.Commands;
using TalosChallenge.WebApi.Application.Addresses.Queries;
using TalosChallenge.WebApi.Application.Common;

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
            CancellationToken ct) =>
        {
            var command = new CreateAddressCommand(
                userId,
                request.Street,
                request.City,
                request.Country,
                request.State,
                request.ZipCode,
                request.IsDefault);

            var validation = await validator.ValidateAsync(command, ct);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var result = await handler.HandleAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/addresses/{result.Value!.Id}", result.Value)
                : result.Error!.ToProblem();
        })
        .WithName("CreateAddress")
        .Produces<AddressResponse>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

        userAddresses.MapGet("/", async (
            int userId,
            GetAddressesByUserIdHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetAddressesByUserIdQuery(userId), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error!.ToProblem();
        })
        .WithName("GetAddressesByUserId")
        .Produces<IReadOnlyList<AddressResponse>>()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

        var addresses = app.MapGroup("/addresses").WithTags("Addresses");

        addresses.MapPut("/{id:int}", async (
            int id,
            UpdateAddressRequest request,
            IValidator<UpdateAddressCommand> validator,
            UpdateAddressHandler handler,
            CancellationToken ct) =>
        {
            var command = new UpdateAddressCommand(
                id,
                request.Street,
                request.City,
                request.Country,
                request.State,
                request.ZipCode,
                request.IsDefault);

            var validation = await validator.ValidateAsync(command, ct);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var result = await handler.HandleAsync(command, ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error!.ToProblem();
        })
        .WithName("UpdateAddress")
        .Produces<AddressResponse>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

        addresses.MapDelete("/{id:int}", async (
            int id,
            DeleteAddressHandler handler,
            CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new DeleteAddressCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : result.Error!.ToProblem();
        })
        .WithName("DeleteAddress")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
