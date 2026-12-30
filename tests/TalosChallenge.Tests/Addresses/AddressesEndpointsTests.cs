using System.Net;
using System.Net.Http.Json;
using TalosChallenge.Tests.Infrastructure;
using TalosChallenge.WebApi.Application.Addresses;
using TalosChallenge.WebApi.Application.Users;

namespace TalosChallenge.Tests.Addresses;

/// <summary>
/// Tests de integración para los endpoints CRUD de <c>Addresses</c>.
/// </summary>
public sealed class AddressesEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    /// <summary>
    /// Inicializa la clase de tests con la factory compartida (SQLite en memoria).
    /// </summary>
    public AddressesEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<UserResponse> CreateTestUserAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/users", new
        {
            name = "Usuario Test",
            email = $"addr-{Guid.NewGuid():N}@ejemplo.com",
            password = "Password123!"
        });
        response.EnsureSuccessStatusCode();

        var user = await response.Content.ReadFromJsonAsync<UserResponse>();
        Assert.NotNull(user);
        return user;
    }

    /// <summary>
    /// Recorre el flujo completo de creación, listado por usuario, actualización y eliminación de direcciones.
    /// </summary>
    [Fact]
    public async Task CreateListUpdateDeleteAddress_FullCrudFlow_Works()
    {
        var client = _factory.CreateAuthorizedClient();
        var user = await CreateTestUserAsync(client);

        // 1. Crear primera dirección como principal (POST /users/{userId}/addresses)
        var firstResponse = await client.PostAsJsonAsync($"/users/{user.Id}/addresses", new
        {
            street = "Av. Principal 123",
            city = "Asunción",
            country = "Paraguay",
            state = "Central",
            zipCode = "1209",
            isDefault = true
        });
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        var first = await firstResponse.Content.ReadFromJsonAsync<AddressResponse>();
        Assert.NotNull(first);
        Assert.True(first.IsDefault);

        // 2. Crear segunda dirección también como principal (debe desmarcar la primera)
        var secondResponse = await client.PostAsJsonAsync($"/users/{user.Id}/addresses", new
        {
            street = "Calle Secundaria 456",
            city = "Luque",
            country = "Paraguay",
            isDefault = true
        });
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);
        var second = await secondResponse.Content.ReadFromJsonAsync<AddressResponse>();
        Assert.NotNull(second);
        Assert.True(second.IsDefault);

        // 3. Listar direcciones del usuario (GET /users/{userId}/addresses)
        var listResponse = await client.GetAsync($"/users/{user.Id}/addresses");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<List<AddressResponse>>();
        Assert.NotNull(list);
        Assert.Equal(2, list.Count);
        Assert.Single(list, a => a.IsDefault);
        Assert.Equal(second.Id, list.First(a => a.IsDefault).Id);

        // 4. Actualizar dirección (PUT /addresses/{id})
        var updateResponse = await client.PutAsJsonAsync($"/addresses/{first.Id}", new
        {
            street = "Av. Actualizada 789",
            city = "San Lorenzo",
            country = "Paraguay",
            state = "Central",
            zipCode = "2160",
            isDefault = true
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<AddressResponse>();
        Assert.NotNull(updated);
        Assert.Equal("Av. Actualizada 789", updated.Street);
        Assert.True(updated.IsDefault);

        // 5. Eliminar dirección (DELETE /addresses/{id})
        var deleteResponse = await client.DeleteAsync($"/addresses/{second.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        // 6. Eliminar de nuevo -> 404
        var deleteAgain = await client.DeleteAsync($"/addresses/{second.Id}");
        Assert.Equal(HttpStatusCode.NotFound, deleteAgain.StatusCode);
    }

    /// <summary>
    /// Verifica que crear o listar direcciones de un usuario inexistente devuelva <c>404 Not Found</c>.
    /// </summary>
    [Fact]
    public async Task Addresses_ForNonExistentUser_Returns404()
    {
        var client = _factory.CreateAuthorizedClient();

        var postResponse = await client.PostAsJsonAsync("/users/999999/addresses", new
        {
            street = "Av. 123",
            city = "Ciudad",
            country = "País"
        });
        Assert.Equal(HttpStatusCode.NotFound, postResponse.StatusCode);

        var getResponse = await client.GetAsync("/users/999999/addresses");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    /// <summary>
    /// Verifica que las reglas de FluentValidation rechacen datos obligatorios vacíos con <c>400 Bad Request</c>.
    /// </summary>
    [Fact]
    public async Task CreateAddress_InvalidPayload_Returns400()
    {
        var client = _factory.CreateAuthorizedClient();
        var user = await CreateTestUserAsync(client);

        var response = await client.PostAsJsonAsync($"/users/{user.Id}/addresses", new
        {
            street = "",
            city = "",
            country = ""
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Verifica que actualizar una dirección inexistente devuelva <c>404 Not Found</c>.
    /// </summary>
    [Fact]
    public async Task UpdateAddress_NonExistent_Returns404()
    {
        var client = _factory.CreateAuthorizedClient();

        var response = await client.PutAsJsonAsync("/addresses/999999", new
        {
            street = "Av. 123",
            city = "Ciudad",
            country = "País",
            isDefault = false
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
