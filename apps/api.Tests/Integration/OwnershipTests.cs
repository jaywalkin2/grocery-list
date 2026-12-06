using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using GroceryList.Api.Endpoints;
using GroceryList.Api.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GroceryList.Api.Tests.Integration;

/// <summary>
/// Another user's list or item must look exactly like one that doesn't exist: 404, never 403,
/// and nothing changes. Phase 3 keeps these tests and only changes how ActAs/ClientFor log in.
/// </summary>
public class OwnershipTests(ApiFixture api) : ApiTest(api)
{
    /// <summary>The owner's list with one item, and a client for an intruder.</summary>
    private async Task<(ListDetail List, ItemDto Item, HttpClient Intruder)> ArrangeAsync()
    {
        var (_, owner) = await NewUserAsync();
        var list = await CreateListAsync(owner, "Owner's list");
        var item = await CreateItemAsync(owner, list.Id, "Milk", 2, "Dairy");
        var (_, intruder) = await NewUserAsync();
        return (list, item, intruder);
    }

    [Fact]
    public async Task Someone_elses_lists_are_not_in_your_list_of_lists()
    {
        var (_, _, intruder) = await ArrangeAsync();

        Assert.Empty((await intruder.GetFromJsonAsync<List<ListSummary>>("/lists", Ct))!);
    }

    [Fact]
    public async Task Get_someone_elses_list_is_404()
    {
        var (list, _, intruder) = await ArrangeAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await intruder.GetAsync($"/lists/{list.Id}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Rename_someone_elses_list_is_404_and_changes_nothing()
    {
        var (list, _, intruder) = await ArrangeAsync();

        var response = await intruder.PatchAsJsonAsync($"/lists/{list.Id}", new { name = "Mine now" }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = Api.CreateDbContext();
        Assert.Equal("Owner's list", (await db.Lists.SingleAsync(l => l.Id == list.Id, Ct)).Name);
    }

    [Fact]
    public async Task Delete_someone_elses_list_is_404_and_keeps_it()
    {
        var (list, _, intruder) = await ArrangeAsync();

        var response = await intruder.DeleteAsync($"/lists/{list.Id}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = Api.CreateDbContext();
        Assert.True(await db.Lists.AnyAsync(l => l.Id == list.Id, Ct));
    }

    [Fact]
    public async Task Add_an_item_to_someone_elses_list_is_404_and_adds_nothing()
    {
        var (list, _, intruder) = await ArrangeAsync();

        var response = await intruder.PostAsJsonAsync($"/lists/{list.Id}/items", new { name = "Sneaky", quantity = 1 }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = Api.CreateDbContext();
        Assert.Equal(1, await db.Items.CountAsync(i => i.ListId == list.Id, Ct));
    }

    [Fact]
    public async Task Update_an_item_in_someone_elses_list_is_404_and_changes_nothing()
    {
        var (list, item, intruder) = await ArrangeAsync();

        var response = await intruder.PatchAsJsonAsync(
            $"/lists/{list.Id}/items/{item.Id}", new { name = "Changed", @checked = true }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = Api.CreateDbContext();
        var stored = await db.Items.SingleAsync(i => i.Id == item.Id, Ct);
        Assert.Equal(("Milk", false), (stored.Name, stored.Checked));
    }

    [Fact]
    public async Task Update_someone_elses_item_through_your_own_list_is_404()
    {
        var (_, item, intruder) = await ArrangeAsync();
        var intrudersList = await CreateListAsync(intruder);

        var response = await intruder.PatchAsJsonAsync(
            $"/lists/{intrudersList.Id}/items/{item.Id}", new { @checked = true }, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_an_item_in_someone_elses_list_is_404_and_keeps_it()
    {
        var (list, item, intruder) = await ArrangeAsync();

        var response = await intruder.DeleteAsync($"/lists/{list.Id}/items/{item.Id}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = Api.CreateDbContext();
        Assert.True(await db.Items.AnyAsync(i => i.Id == item.Id, Ct));
    }

    [Fact]
    public async Task Delete_someone_elses_item_through_your_own_list_is_404_and_keeps_it()
    {
        var (_, item, intruder) = await ArrangeAsync();
        var intrudersList = await CreateListAsync(intruder);

        var response = await intruder.DeleteAsync($"/lists/{intrudersList.Id}/items/{item.Id}", Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        await using var db = Api.CreateDbContext();
        Assert.True(await db.Items.AnyAsync(i => i.Id == item.Id, Ct));
    }

    [Fact]
    public async Task Someone_elses_list_and_a_missing_list_get_the_same_response()
    {
        var (list, _, intruder) = await ArrangeAsync();

        var theirs = await intruder.GetAsync($"/lists/{list.Id}", Ct);
        var missing = await intruder.GetAsync($"/lists/{Guid.CreateVersion7()}", Ct);

        Assert.Equal(missing.StatusCode, theirs.StatusCode);
        Assert.Equal(await BodyWithoutTraceIdAsync(missing), await BodyWithoutTraceIdAsync(theirs));
    }

    /// <summary>The problem body minus traceId, which differs on every request.</summary>
    private static async Task<string> BodyWithoutTraceIdAsync(HttpResponseMessage response)
    {
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!.AsObject();
        body.Remove("traceId");
        return body.ToJsonString();
    }
}
