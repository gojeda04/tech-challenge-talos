using FluentValidation;
using TalosChallenge.WebApi.Application.Users.Commands;
using TalosChallenge.WebApi.Application.Users.Queries;
using TalosChallenge.WebApi.Common;

namespace TalosChallenge.WebApi.Endpoints;

public static class UsersEndpoints
{
    public static IEndpointRouteBuilder MapUsersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/users").WithTags("Users");

        group.MapPost("/", async (
            CreateUserCommand command,
            IValidator<CreateUserCommand> validator,
            CreateUserHandler handler,
            CancellationToken cancellationToken) =>
        {
            var validation = await validator.ValidateAsync(command, cancellationToken);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var result = await handler.HandleAsync(command, cancellationToken);
            return result.IsSuccess
                ? Results.Created($"/users/{result.Value!.Id}", result.Value)
                : result.Error!.ToProblem();
        });

        group.MapGet("/", async (
            bool? isActive,
            IValidator<GetUsersQuery> validator,
            GetUsersHandler handler,
            CancellationToken cancellationToken,
            int page = 1,
            int pageSize = 10) =>
        {
            var query = new GetUsersQuery(isActive, page, pageSize);

            var validation = await validator.ValidateAsync(query, cancellationToken);
            if (!validation.IsValid)
            {
                return Results.ValidationProblem(validation.ToDictionary());
            }

            var users = await handler.HandleAsync(query, cancellationToken);
            return Results.Ok(users);
        });

        group.MapGet("/{id:int}", async (
            int id,
            GetUserByIdHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new GetUserByIdQuery(id), cancellationToken);
            return result.IsSuccess
                ? Results.Ok(result.Value)
                : result.Error!.ToProblem();
        });

        group.MapPut("/{id:int}", async (
            int id,
            UpdateUserRequest request,
            IValidator<UpdateUserCommand> validator,
            UpdateUserHandler handler,
            CancellationToken cancellationToken) =>
        {
            var command = new UpdateUserCommand(id, request.Name, request.Email, request.IsActive);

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

        group.MapDelete("/{id:int}", async (
            int id,
            DeleteUserHandler handler,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(new DeleteUserCommand(id), cancellationToken);
            return result.IsSuccess
                ? Results.NoContent()
                : result.Error!.ToProblem();
        });

        return app;
    }
}
