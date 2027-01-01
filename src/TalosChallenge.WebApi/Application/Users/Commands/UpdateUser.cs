using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TalosChallenge.WebApi.Application.Common;
using TalosChallenge.WebApi.Infrastructure.Database;
using TalosChallenge.WebApi.Extensions;

namespace TalosChallenge.WebApi.Application.Users.Commands;

public sealed record UpdateUserRequest(string Name, string Email, bool IsActive) : INormalizable<UpdateUserRequest>
{
    public UpdateUserRequest Normalize() => this with
    {
        Name = TextNormalizer.Clean(Name),
        Email = TextNormalizer.Email(Email)
    };
}
public sealed record UpdateUserCommand(int Id, string Name, string Email, bool IsActive);

public sealed class UpdateUserValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("El nombre es obligatorio.")
            .MaximumLength(120).WithMessage("El nombre no puede superar los 120 caracteres.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("El email es obligatorio.")
            .EmailAddress().WithMessage("El email no tiene un formato válido.")
            .MaximumLength(180).WithMessage("El email no puede superar los 180 caracteres.");
    }
}

public sealed class UpdateUserHandler(AppDbContext db)
{
    public async Task<Result<UserResponse>> HandleAsync(
        UpdateUserCommand command,
        CancellationToken ct = default)
    {
        var user = await db.Users.GetByIdAsync(command.Id, ct);

        if (user is null)
        {
            return Result<UserResponse>.Failure(new Error(
                "user.not_found",
                $"No se encontró el usuario con Id {command.Id}.",
                ErrorType.NotFound));
        }

        var normalizedEmail = command.Email.Trim().ToLowerInvariant();
        var normalizedName = command.Name.Trim();

        var emailInUse = await db.Users
            .AnyAsync(u => u.Id != command.Id && u.Email.ToLower() == normalizedEmail, ct);

        if (emailInUse)
        {
            return Result<UserResponse>.Failure(new Error(
                "user.email_exists",
                "Ya existe otro usuario registrado con ese email.",
                ErrorType.Conflict));
        }

        user.Update(normalizedName, normalizedEmail, command.IsActive);
        await db.SaveChangesAsync(ct);

        return Result<UserResponse>.Success(UserResponse.FromEntity(user));
    }
}
