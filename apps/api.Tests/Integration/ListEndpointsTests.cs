using System.Net;
using System.Net.Http.Json;
using GroceryList.Api.Endpoints;
using GroceryList.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GroceryList.Api.Tests.Integration;

public class ListEndpointsTests(ApiFixture api) : ApiTest(api)
{
    [Fact]
    public async Task Create_list_trims_the_name_and_returns_it_with_a_share_token()
    {
        var (_, client) = await NewUserAsync();

        var response = await client.PostAsJsonAsync("/lists", new { name = "  Weekly shop  " }, Ct);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var list = (await response.Content.ReadFromJsonAsync<ListDetail>(Ct))!;
        Assert.Equal("Weekly shop", list.Name);
        Assert.Empty(list.Items);
        Assert.Equal($"/lists/{list.Id}", response.Headers.Location?.ToString());
        // 16 random bytes, base64url. The web app's isShareToken accepts exactly this shape.
        Assert.Matches("^[A-Za-z0-9_-]{22}$", list.ShareToken);
    }

    [Fact]
    public async Task Each_list_gets_a_different_share_token()
    {
        var (_, client) = await NewUserAsync();

        var first = await CreateListAsync(client);
        var second = await CreateListAsync(client);

        Assert.NotEqual(first.ShareToken, second.ShareToken);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Create_list_without_a_name_is_a_validation_error(string? name)
    {
        var (_, client) = await NewUserAsync();

        var response = await client.PostAsJsonAsync("/lists", new { name }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["name"], await ReadErrorFieldsAsync(response));
    }

    [Fact]
    public async Task Create_list_with_a_name_over_100_characters_is_a_validation_error()
    {
        var (_, client) = await NewUserAsync();

        var response = await client.PostAsJsonAsync("/lists", new { name = new string('a', 101) }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["name"], await ReadErrorFieldsAsync(response));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("""{ "name": 5 }""")]
    public async Task Create_list_with_an_unreadable_body_is_400_not_500(string json)
    {
        var (_, client) = await NewUserAsync();

        var response = await SendJsonAsync(client, HttpMethod.Post, "/lists", json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        // Not a validation problem: there's no errors map. The BFF relies on telling these apart.
        Assert.Empty(await ReadErrorFieldsAsync(response));
    }

    [Fact]
    public async Task Get_lists_returns_only_your_lists_newest_first_with_item_counts()
    {
        var (_, client) = await NewUserAsync();
        var (_, otherClient) = await NewUserAsync();
        var older = await CreateListAsync(client, "Older");
        await CreateItemAsync(client, older.Id, "Milk");
        await CreateItemAsync(client, older.Id, "Eggs");
        var newer = await CreateListAsync(client, "Newer");
        await CreateListAsync(otherClient, "Someone else's");

        var lists = await client.GetFromJsonAsync<List<ListSummary>>("/lists", Ct);

        Assert.Equal([(newer.Id, "Newer", 0), (older.Id, "Older", 2)], lists!.Select(l => (l.Id, l.Name, l.ItemCount)));
    }

    [Fact]
    public async Task Get_lists_is_empty_for_a_new_user()
    {
        var (_, client) = await NewUserAsync();

        Assert.Empty((await client.GetFromJsonAsync<List<ListSummary>>("/lists", Ct))!);
    }

    [Fact]
    public async Task Get_list_returns_the_list_with_its_items()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client, "Groceries");
        var milk = await CreateItemAsync(client, list.Id, "Milk", 2, "Dairy");

        var result = await client.GetFromJsonAsync<ListDetail>($"/lists/{list.Id}", Ct);

        Assert.Equal("Groceries", result!.Name);
        Assert.Equal(list.ShareToken, result.ShareToken);
        Assert.Equal([milk], result.Items);
    }

    [Fact]
    public async Task Get_list_that_does_not_exist_is_404()
    {
        var (_, client) = await NewUserAsync();

        var response = await client.GetAsync($"/lists/{Guid.CreateVersion7()}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_list_with_an_id_that_is_not_a_guid_is_404()
    {
        var (_, client) = await NewUserAsync();

        var response = await client.GetAsync("/lists/not-a-guid", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Rename_list_trims_and_saves_the_new_name()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client, "Old");
        await CreateItemAsync(client, list.Id, "Milk");

        var response = await client.PatchAsJsonAsync($"/lists/{list.Id}", new { name = " New " }, Ct);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var renamed = (await response.Content.ReadFromJsonAsync<ListDetail>(Ct))!;
        Assert.Equal("New", renamed.Name);
        Assert.Single(renamed.Items);
        Assert.Equal("New", (await client.GetFromJsonAsync<ListDetail>($"/lists/{list.Id}", Ct))!.Name);
    }

    [Fact]
    public async Task Rename_list_to_an_empty_name_is_a_validation_error_and_changes_nothing()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client, "Keep me");

        var response = await client.PatchAsJsonAsync($"/lists/{list.Id}", new { name = " " }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["name"], await ReadErrorFieldsAsync(response));
        Assert.Equal("Keep me", (await client.GetFromJsonAsync<ListDetail>($"/lists/{list.Id}", Ct))!.Name);
    }

    [Fact]
    public async Task Rename_list_that_does_not_exist_is_404()
    {
        var (_, client) = await NewUserAsync();

        var response = await client.PatchAsJsonAsync($"/lists/{Guid.CreateVersion7()}", new { name = "New" }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_list_removes_it_and_its_items()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);
        await CreateItemAsync(client, list.Id, "Milk");

        var response = await client.DeleteAsync($"/lists/{list.Id}", Ct);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/lists/{list.Id}", Ct)).StatusCode);
        await using var db = Api.CreateDbContext();
        Assert.False(await db.Items.AnyAsync(i => i.ListId == list.Id, Ct));
    }

    [Fact]
    public async Task Deleting_a_list_twice_is_404_the_second_time()
    {
        var (_, client) = await NewUserAsync();
        var list = await CreateListAsync(client);
        await client.DeleteAsync($"/lists/{list.Id}", Ct);

        var response = await client.DeleteAsync($"/lists/{list.Id}", Ct);

        // The BFF must treat this as done (ISSUES.md #1); the API's answer is correct.
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
