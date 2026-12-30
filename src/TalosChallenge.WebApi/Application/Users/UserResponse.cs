using TalosChallenge.WebApi.Domain.Entities;

namespace TalosChallenge.WebApi.Application.Users;

/// <summary>
/// DTO de salida para usuarios. Nunca expone PasswordHash ni PasswordSalt.
/// </summary>
public sealed record UserResponse(
    int Id,
    string Name,
    string Email,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime? UpdatedAtUtc)
{
    public static UserResponse FromEntity(User user) => new(
        user.Id,
        user.Name,
        user.Email,
        user.IsActive,
        user.CreatedAtUtc,
        user.UpdatedAtUtc);
}
