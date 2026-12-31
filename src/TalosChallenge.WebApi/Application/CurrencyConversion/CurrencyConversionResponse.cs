using TalosChallenge.WebApi.Application.Common;

namespace TalosChallenge.WebApi.Application.CurrencyConversion
{
    /// <summary>
    /// DTO de salida para la conversión de divisas.
    /// </summary>
    public sealed record CurrencyConversionResponse(
        string FromCurrency,
        string ToCurrency,
        decimal OriginalAmount,
        decimal ConvertedAmount) : Response;
}
