namespace TalosChallenge.WebApi.Domain.Entities;

public abstract class BaseEntity
{
    public int Id { get; private set; }
    public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; private set; }

    internal void SetCreatedAtUtc(DateTime utcNow)
    {
        CreatedAtUtc = utcNow;
    }

    internal void SetUpdatedAtUtc(DateTime utcNow)
    {
        UpdatedAtUtc = utcNow;
    }
}