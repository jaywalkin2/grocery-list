using System.Net;
using System.Text.Json;
using GroceryList.Api.Tests.Infrastructure;

namespace GroceryList.Api.Tests.Integration;

public class SharedEndpointsTests(ApiFixture api) : ApiTest(api)
{
    [Fact]
    public async Task Shared_list_works_without_a_user_and_returns_names_and_items()
    {
        var (_, owner) = await NewUserAsync();
        var list = await CreateListAsync(owner, "Party");
        await CreateItemAsync(owner, list.Id, "Crisps", 3, "Snacks");
        var lemonade = await CreateItemAsync(owner, list.Id, "Lemonade");
        await owner.PatchAsync($"/lists/{list.Id}/items/{lemonade.Id}",
            new StringContent("""{ "checked": true }""", System.Text.Encoding.UTF8, "application/json"), Ct);

        var response = await Api.AnonymousClient().GetAsync($"/shared/{list.ShareToken}", Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        Assert.Equal("Party", json.RootElement.GetProperty("name").GetString());
        var items = json.RootElement.GetProperty("items").EnumerateArray()
            .Select(i => (
                i.GetProperty("name").GetString(),
                i.GetProperty("quantity").GetInt32(),
                i.GetProperty("category").GetString(),
                i.GetProperty("checked").GetBoolean()))
            // Items made in the same millisecond can come back in either order, so don't test the order.
            .OrderBy(i => i.Item1, StringComparer.Ordinal)
            .ToList();
        Assert.Equal([("Crisps", 3, "Snacks", false), ("Lemonade", 1, null, true)], items);
    }

    [Fact]
    public async Task Shared_list_has_no_ids_and_nothing_about_the_owner()
    {
        var (_, owner) = await NewUserAsync();
        var list = await CreateListAsync(owner);
        await CreateItemAsync(owner, list.Id);

        var body = await Api.AnonymousClient().GetStringAsync($"/shared/{list.ShareToken}", Ct);

        // Read the raw JSON: deserializing into the DTO would silently drop extra fields,
        // which are exactly what this test is looking for.
        using var json = JsonDocument.Parse(body);
        Assert.Equal(["items", "name"], PropertyNames(json.RootElement));
        Assert.All(json.RootElement.GetProperty("items").EnumerateArray(),
            item => Assert.Equal(["category", "checked", "name", "quantity"], PropertyNames(item)));
        Assert.DoesNotContain(list.Id.ToString(), body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Shared_list_with_no_items_has_an_empty_items_array()
    {
        var (_, owner) = await NewUserAsync();
        var list = await CreateListAsync(owner, "Empty");

        using var json = JsonDocument.Parse(await Api.AnonymousClient().GetStringAsync($"/shared/{list.ShareToken}", Ct));

        Assert.Equal(0, json.RootElement.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Unknown_share_token_is_404()
    {
        var response = await Api.AnonymousClient().GetAsync("/shared/AAAAAAAAAAAAAAAAAAAAAA", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Share_token_of_a_deleted_list_is_404()
    {
        var (_, owner) = await NewUserAsync();
        var list = await CreateListAsync(owner);
        await owner.DeleteAsync($"/lists/{list.Id}", Ct);

        var response = await Api.AnonymousClient().GetAsync($"/shared/{list.ShareToken}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static string[] PropertyNames(JsonElement element) =>
        element.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal).ToArray();
}
