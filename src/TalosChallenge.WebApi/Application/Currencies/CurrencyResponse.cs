namespace TalosChallenge.WebApi.Application.Currencies
{
    using TalosChallenge.WebApi.Application.Common;
    using TalosChallenge.WebApi.Domain.Entities;


    /// <summary>
    /// DTO de salida para monedas.
    /// </summary>
    public sealed record CurrencyResponse(
        int Id,
        string Code,
        string Name,
        decimal RateToBase,
        DateTime CreatedAtUtc,
        DateTime? UpdatedAtUtc) : Response
    {
        public static CurrencyResponse FromEntity(Currency currency) => new(
            currency.Id,
            currency.Code,
            currency.Name,
            currency.RateToBase,
            currency.CreatedAtUtc,
            currency.UpdatedAtUtc);
    }
}
