namespace TalosChallenge.WebApi.Domain.Entities;

public sealed class Currency : BaseEntity
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal RateToBase { get; private set; }

    private Currency() { } // Requerido por EF Core

    public Currency(string code, string name, decimal rateToBase)
    {
        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        RateToBase = rateToBase;
    }

    public void Update(string name, decimal rateToBase)
    {
        Name = name.Trim();
        RateToBase = rateToBase;
    }
}