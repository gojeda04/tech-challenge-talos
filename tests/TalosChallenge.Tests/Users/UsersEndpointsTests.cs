using System.Net;
using System.Net.Http.Json;
using TalosChallenge.Tests.Infrastructure;
using TalosChallenge.WebApi.Application.Users;
using TalosChallenge.WebApi.Application.Common;

namespace TalosChallenge.Tests.Users;

/// <summary>
/// Tests de integración para los endpoints CRUD de <c>/users</c> y la autenticación por <c>X-API-KEY</c>.
/// </summary>
public sealed class UsersEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    /// <summary>
    /// Inicializa la clase de tests con la factory compartida (SQLite en memoria).
    /// </summary>
    public UsersEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    /// <summary>
    /// Verifica que una petición sin el header <c>X-API-KEY</c> sea rechazada con <c>401 Unauthorized</c>.
    /// </summary>
    [Fact]
    public async Task GetUsers_WithoutApiKey_Returns401()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// Verifica que una petición con una <c>X-API-KEY</c> inválida sea rechazada con <c>401 Unauthorized</c>.
    /// </summary>
    [Fact]
    public async Task GetUsers_WithInvalidApiKey_Returns401()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-API-KEY", "clave-invalida");

        var response = await client.GetAsync("/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    /// <summary>
    /// Recorre el flujo completo de creación, consulta por Id, listado paginado,
    /// actualización y eliminación de un usuario.
    /// </summary>
    [Fact]
    public async Task CreateGetUpdateDeleteUser_FullCrudFlow_Works()
    {
        var client = _factory.CreateAuthorizedClient();
        // Email único para aislar este test del resto que comparten la misma base en memoria.
        var email = $"crud-{Guid.NewGuid():N}@ejemplo.com";

        // 1. Crear usuario (POST /users)
        var createResponse = await client.PostAsJsonAsync("/users", new
        {
            name = "Ana López",
            email,
            password = "Password123!"
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var created = await createResponse.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(created);
        Assert.Equal("Ana López", created.Name);
        Assert.Equal(email, created.Email);
        Assert.True(created.IsActive);

        // 2. Consultar usuario por Id (GET /users/{id})
        var getResponse = await client.GetAsync($"/users/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        // 3. Listar usuarios paginado (GET /users?page=1&pageSize=10)
        var listResponse = await client.GetAsync("/users?page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var paged = await listResponse.Content.ReadFromJsonAsync<PagedResult<UserResponse>>();
        Assert.NotNull(paged);
        Assert.Contains(paged.Items, u => u.Id == created.Id);

        // 4. Actualizar usuario (PUT /users/{id})
        var updateResponse = await client.PutAsJsonAsync($"/users/{created.Id}", new
        {
            name = "Ana María López",
            email,
            isActive = false
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(updated);
        Assert.Equal("Ana María López", updated.Name);
        Assert.False(updated.IsActive);

        // 5. Eliminar usuario (DELETE /users/{id})
        var deleteResponse = await client.DeleteAsync($"/users/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // 6. Verificar que ya no existe tras eliminarlo (404 Not Found)
        var afterDelete = await client.GetAsync($"/users/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    /// <summary>
    /// Verifica que intentar registrar un usuario con un email ya existente devuelva <c>409 Conflict</c>.
    /// </summary>
    [Fact]
    public async Task CreateUser_DuplicateEmail_Returns409()
    {
        var client = _factory.CreateAuthorizedClient();
        var email = $"dup-{Guid.NewGuid():N}@ejemplo.com";

        var first = await client.PostAsJsonAsync("/users", new
        {
            name = "User One",
            email,
            password = "Password123!"
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync("/users", new
        {
            name = "User Two",
            email,
            password = "Password123!"
        });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    /// <summary>
    /// Verifica que las reglas de FluentValidation rechacen datos inválidos con <c>400 Bad Request</c>.
    /// </summary>
    [Fact]
    public async Task CreateUser_InvalidPayload_Returns400()
    {
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PostAsJsonAsync("/users", new
        {
            name = "",
            email = "no-es-email",
            password = "123"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Verifica que consultar un Id inexistente devuelva <c>404 Not Found</c>.
    /// </summary>
    [Fact]
    public async Task GetUserById_NonExistent_Returns404()
    {
        var client = _factory.CreateAuthorizedClient();

        var response = await client.GetAsync("/users/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}