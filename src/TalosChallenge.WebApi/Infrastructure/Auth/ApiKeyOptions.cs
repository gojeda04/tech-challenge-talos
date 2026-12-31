namespace TalosChallenge.WebApi.Infrastructure.Auth
{
    public sealed class ApiKeyOptions
    {
        public const string SectionName = "ApiKey";
        public const string HeaderName = "X-API-KEY";

        public string Key { get; init; } = string.Empty;
    }
}
