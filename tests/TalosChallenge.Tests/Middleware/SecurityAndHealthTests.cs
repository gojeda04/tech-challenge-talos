using System.Net;
using System.Net.Http.Json;
using TalosChallenge.Tests.Infrastructure;
using TalosChallenge.WebApi.Application.Users;

namespace TalosChallenge.Tests.Middleware;

/// <summary>
/// Tests de integración para <c>/health</c>, sanitización de entrada,
/// rechazo de campos JSON no previstos y auditoría en archivo <c>.log</c>.
/// </summary>
public sealed class SecurityAndHealthTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public SecurityAndHealthTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Health_WithoutApiKey_Returns200Healthy()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", body);
    }

    [Fact]
    public async Task CreateUser_SanitizesTextPreservesApostrophe_AndWritesAuditLog()
    {
        var client = _factory.CreateAuthorizedClient();
        var unique = Guid.NewGuid().ToString("N");

        var response = await client.PostAsJsonAsync("/users", new
        {
            name = "  Ana   O'Brien ",
            email = $"  ANA.{unique}@Ejemplo.COM  ",
            password = "Password123!"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(created);
        Assert.Equal("Ana O'Brien", created.Name);
        Assert.Equal($"ana.{unique}@ejemplo.com", created.Email);

        // Verifica que la auditoría se escribió en el .log y enmascaró hash/salt.
        Assert.True(File.Exists(_factory.AuditLogPath));
        var logContent = await File.ReadAllTextAsync(_factory.AuditLogPath);
        Assert.Contains("\"Entidad\":\"User\"", logContent);
        Assert.Contains("\"Accion\":\"Added\"", logContent);
        Assert.Contains("[oculto]", logContent);
        Assert.DoesNotContain("Password123!", logContent);
    }

    [Fact]
    public async Task CreateUser_WithUnmappedJsonField_Returns400()
    {
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/users", new
        {
            name = "Hacker",
            email = $"extra-{Guid.NewGuid():N}@ejemplo.com",
            password = "Password123!",
            isAdmin = true
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
