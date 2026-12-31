using FluentValidation;
using TalosChallenge.WebApi.Application.Users;
using TalosChallenge.WebApi.Application.Users.Commands;
using TalosChallenge.WebApi.Application.Users.Queries;
using TalosChallenge.WebApi.Application.Common;

namespace TalosChallenge.WebApi.Endpoints;

/// <summary>
/// Mapea los endpoints REST del módulo de Users.
/// </summary>
public static class UsersEndpoints
{
    public static IEndpointRouteBuilder MapUsersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/users").WithTags("Users");

        group.MapPost("/", async (CreateUserCommand command, CreateUserHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(command, ct);
            return result.IsSuccess
                ? Results.Created($"/users/{result.Value!.Id}", result.Value)
                : result.Error!.ToProblem();
        })
        .AddEndpointFilter<ValidationFilter<CreateUserCommand>>()
        .WithName("CreateUser")
        .Produces<UserResponse>(StatusCodes.Status201Created)
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/", async (
            bool? isActive,
            IValidator<GetUsersQuery> validator,
            GetUsersHandler handler,
            CancellationToken ct,
            int page = 1,
            int pageSize = 10) =>
        {
            var query = new GetUsersQuery(isActive, page, pageSize);

            var validation = await validator.ValidateAsync(query, ct);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var users = await handler.HandleAsync(query, ct);
            return Results.Ok(users);
        })
        .WithName("GetUsers")
        .Produces<PagedResult<UserResponse>>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapGet("/{id:int}", async (int id, GetUserByIdHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new GetUserByIdQuery(id), ct);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error!.ToProblem();
        })
        .WithName("GetUserById")
        .Produces<UserResponse>()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id:int}", async (
            int id,
            UpdateUserRequest request,
            IValidator<UpdateUserCommand> validator,
            UpdateUserHandler handler,
            CancellationToken ct) =>
        {
            var command = new UpdateUserCommand(id, request.Name, request.Email, request.IsActive);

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
        .WithName("UpdateUser")
        .Produces<UserResponse>()
        .ProducesValidationProblem()
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id:int}", async (int id, DeleteUserHandler handler, CancellationToken ct) =>
        {
            var result = await handler.HandleAsync(new DeleteUserCommand(id), ct);
            return result.IsSuccess
                ? Results.NoContent()
                : result.Error!.ToProblem();
        })
        .WithName("DeleteUser")
        .Produces(StatusCodes.Status204NoContent)
        .ProducesProblem(StatusCodes.Status401Unauthorized)
        .ProducesProblem(StatusCodes.Status404NotFound)
        .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }
}
