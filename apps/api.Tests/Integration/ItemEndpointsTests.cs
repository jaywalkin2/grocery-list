using System.Net;
using System.Net.Http.Json;
using GroceryList.Api.Endpoints;
using GroceryList.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GroceryList.Api.Tests.Integration;

public class ItemEndpointsTests(ApiFixture api) : ApiTest(api)
{
    [Fact]
    public async Task Create_item_trims_its_fields_and_returns_it()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/lists/{list.Id}/items", new { name = " Milk ", quantity = 2, category = " Dairy " }, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var item = (await response.Content.ReadFromJsonAsync<ItemDto>(Ct))!;
        Assert.Equal(("Milk", 2, "Dairy", false), (item.Name, item.Quantity, item.Category, item.Checked));
        Assert.Equal($"/lists/{list.Id}/items/{item.Id}", response.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_item_with_no_category_stores_null(string? category)
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);

        var item = await CreateItemAsync(client, list.Id, category: category);

        Assert.Null(item.Category);
    }

    [Theory]
    [InlineData("", 1, null, "name")]
    [InlineData("Milk", 0, null, "quantity")]
    [InlineData("Milk", 1000, null, "quantity")]
    [InlineData("Milk", 1, "012345678901234567890123456789012345678901234567890", "category")]
    public async Task Create_item_with_an_invalid_field_is_a_validation_error_for_that_field(
        string name, int quantity, string? category, string field)
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);

        var response = await client.PostAsJsonAsync($"/lists/{list.Id}/items", new { name, quantity, category }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal([field], await ReadErrorFieldsAsync(response));
    }

    [Fact]
    public async Task Create_item_reports_every_invalid_field_at_once()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/lists/{list.Id}/items", new { name = "", quantity = 0, category = new string('a', 51) }, Ct);

        Assert.Equal(["category", "name", "quantity"], await ReadErrorFieldsAsync(response));
    }

    [Theory]
    [InlineData("""{ "name": "Milk", "quantity": 2.5 }""")]
    [InlineData("""{ "name": "Milk", "quantity": "5" }""")]
    [InlineData("""{ "name": "Milk", "quantity": 5000000000 }""")]
    [InlineData("""{ "name": "Milk" """)]
    public async Task Create_item_with_an_unreadable_body_is_400_not_500(string json)
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);

        var response = await SendJsonAsync(client, HttpMethod.Post, $"/lists/{list.Id}/items", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await ReadErrorFieldsAsync(response));
    }

    [Fact]
    public async Task Create_item_in_a_list_that_does_not_exist_is_404()
    {
        var (_, client) = await NewUserAsync();

        var response = await client.PostAsJsonAsync(
            $"/lists/{Guid.CreateVersion7()}/items", new { name = "Milk", quantity = 1 }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_item_in_a_list_that_was_just_deleted_is_404()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);
        await client.DeleteAsync($"/lists/{list.Id}", Ct);

        var response = await client.PostAsJsonAsync($"/lists/{list.Id}/items", new { name = "Milk", quantity = 1 }, Ct);

        // The ownership check catches this. The race in ISSUES.md #2 (deleted between
        // the check and the insert) needs its own test with that PR's fix.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_item_changes_only_the_fields_that_are_sent()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);
        var item = await CreateItemAsync(client, list.Id, "Milk", 2, "Dairy");

        var response = await client.PatchAsJsonAsync(
            $"/lists/{list.Id}/items/{item.Id}", new { name = (string?)null, quantity = (int?)null, category = (string?)null, @checked = true }, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(item with { Checked = true }, await response.Content.ReadFromJsonAsync<ItemDto>(Ct));
        Assert.Equal([item with { Checked = true }], (await client.GetFromJsonAsync<ListDetail>($"/lists/{list.Id}", Ct))!.Items);
    }

    [Fact]
    public async Task Update_item_can_change_every_field()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);
        var item = await CreateItemAsync(client, list.Id, "Milk", 2, "Dairy");

        var response = await client.PatchAsJsonAsync(
            $"/lists/{list.Id}/items/{item.Id}", new { name = " Oat milk ", quantity = 3, category = " Drinks ", @checked = true }, Ct);

        Assert.Equal(item with { Name = "Oat milk", Quantity = 3, Category = "Drinks", Checked = true },
            await response.Content.ReadFromJsonAsync<ItemDto>(Ct));
    }

    [Fact]
    public async Task Update_item_with_an_empty_category_clears_it()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);
        var item = await CreateItemAsync(client, list.Id, "Milk", 2, "Dairy");

        var response = await client.PatchAsJsonAsync($"/lists/{list.Id}/items/{item.Id}", new { category = "" }, Ct);

        Assert.Null((await response.Content.ReadFromJsonAsync<ItemDto>(Ct))!.Category);
    }

    [Fact]
    public async Task Update_item_with_an_invalid_field_is_a_validation_error_and_changes_nothing()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);
        var item = await CreateItemAsync(client, list.Id, "Milk", 2);

        var response = await client.PatchAsJsonAsync($"/lists/{list.Id}/items/{item.Id}", new { quantity = 0, @checked = true }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["quantity"], await ReadErrorFieldsAsync(response));
        Assert.Equal([item], (await client.GetFromJsonAsync<ListDetail>($"/lists/{list.Id}", Ct))!.Items);
    }

    [Fact]
    public async Task Update_item_that_does_not_exist_is_404()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);

        var response = await client.PatchAsJsonAsync($"/lists/{list.Id}/items/{Guid.CreateVersion7()}", new { @checked = true }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_item_through_a_different_list_of_yours_is_404()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client, "Has the item");
        var otherList = await CreateListAsync(client, "Doesn't");
        var item = await CreateItemAsync(client, list.Id);

        var response = await client.PatchAsJsonAsync($"/lists/{otherList.Id}/items/{item.Id}", new { @checked = true }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_item_removes_it()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);
        var milk = await CreateItemAsync(client, list.Id, "Milk");
        var eggs = await CreateItemAsync(client, list.Id, "Eggs");

        var response = await client.DeleteAsync($"/lists/{list.Id}/items/{milk.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal([eggs], (await client.GetFromJsonAsync<ListDetail>($"/lists/{list.Id}", Ct))!.Items);
    }

    [Fact]
    public async Task Deleting_an_item_twice_is_404_the_second_time()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);
        var item = await CreateItemAsync(client, list.Id);
        await client.DeleteAsync($"/lists/{list.Id}/items/{item.Id}", Ct);

        var response = await client.DeleteAsync($"/lists/{list.Id}/items/{item.Id}", Ct);

        // The BFF treats this as success (double-click delete).
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_item_through_a_different_list_of_yours_is_404_and_keeps_the_item()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client, "Has the item");
        var otherList = await CreateListAsync(client, "Doesn't");
        var item = await CreateItemAsync(client, list.Id);

        var response = await client.DeleteAsync($"/lists/{otherList.Id}/items/{item.Id}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = Api.CreateDbContext();
        Assert.True(await db.Items.AnyAsync(i => i.Id == item.Id, Ct));
    }
}
