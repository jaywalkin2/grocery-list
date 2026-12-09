using System.Net.Http.Json;
using System.Text.Json;
using GroceryList.Api.Endpoints;

namespace GroceryList.Api.Tests.Infrastructure;

/// <summary>Base class for integration tests: shortcuts for the common arrange steps.</summary>
public abstract class ApiTest(ApiFixture api)
{
    protected ApiFixture Api { get; } = api;

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>A new user and a client acting as them.</summary>
    protected async Task<(Guid UserId, HttpClient Client)> NewUserAsync()
    {
        var userId = await Api.CreateUserAsync(Ct);
        return (userId, Api.ClientFor(userId));
    }

    protected static async Task<ListDetail> CreateListAsync(HttpClient client, string name = "Groceries")
    {
        var response = await client.PostAsJsonAsync("/lists", new { name }, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ListDetail>(Ct))!;
    }

    protected static async Task<ItemDto> CreateItemAsync(
        HttpClient client, Guid listId, string name = "Milk", int quantity = 1, string? category = null)
    {
        var response = await client.PostAsJsonAsync($"/lists/{listId}/items", new { name, quantity, category }, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ItemDto>(Ct))!;
    }

    /// <summary>Sends a raw JSON body, for requests a typed client couldn't make (wrong types, bad JSON).</summary>
    protected static Task<HttpResponseMessage> SendJsonAsync(HttpClient client, HttpMethod method, string url, string json) =>
        client.SendAsync(new HttpRequestMessage(method, url)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
        }, Ct);

    /// <summary>The field names in a validation problem's <c>errors</c> map. Empty if the body has no such map.</summary>
    protected static async Task<string[]> ReadErrorFieldsAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return json.RootElement.TryGetProperty("errors", out var errors)
            ? errors.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray()
            : [];
    }
}
