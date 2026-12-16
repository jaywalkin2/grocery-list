using GroceryList.Api.Data;

namespace GroceryList.Api.Tests.Unit;

/// <summary>
/// The owner-scoping filters, run on in-memory data. This checks the logic only;
/// the integration tests check that EF turns it into the right SQL.
/// </summary>
public class QueriesTests
{
    private static readonly Guid Alice = Guid.CreateVersion7();
    private static readonly Guid Bob = Guid.CreateVersion7();

    private static (List<ShoppingList> Lists, List<Item> Items) Data()
    {
        var alices = NewList(Alice, "Alice's");
        var bobs = NewList(Bob, "Bob's");
        var items = new List<Item> { NewItem(alices, "Milk"), NewItem(bobs, "Eggs") };
        return ([alices, bobs], items);
    }

    [Fact]
    public void OwnedBy_returns_only_the_owners_lists()
    {
        var (lists, _) = Data();

        var result = lists.AsQueryable().OwnedBy(Alice).ToList();

        Assert.Equal(["Alice's"], result.Select(l => l.Name));
    }

    [Fact]
    public void OwnedBy_returns_nothing_for_an_unknown_owner()
    {
        var (lists, _) = Data();

        Assert.Empty(lists.AsQueryable().OwnedBy(Guid.CreateVersion7()));
    }

    [Fact]
    public void InOwnedList_returns_items_in_the_owners_list()
    {
        var (lists, items) = Data();
        var alices = lists.Single(l => l.OwnerId == Alice);

        var result = items.AsQueryable().InOwnedList(Alice, alices.Id).ToList();

        Assert.Equal(["Milk"], result.Select(i => i.Name));
    }

    [Fact]
    public void InOwnedList_returns_nothing_for_someone_elses_list()
    {
        var (lists, items) = Data();
        var bobs = lists.Single(l => l.OwnerId == Bob);

        // Alice asks for Bob's list by its real id: it must look like it doesn't exist.
        Assert.Empty(items.AsQueryable().InOwnedList(Alice, bobs.Id));
    }

    [Fact]
    public void InOwnedList_returns_nothing_when_the_list_id_is_wrong()
    {
        var (_, items) = Data();

        Assert.Empty(items.AsQueryable().InOwnedList(Alice, Guid.CreateVersion7()));
    }

    private static ShoppingList NewList(Guid ownerId, string name) => new()
    {
        Id = Guid.CreateVersion7(),
        OwnerId = ownerId,
        Name = name,
        ShareToken = Guid.NewGuid().ToString("N"),
    };

    private static Item NewItem(ShoppingList list, string name)
    {
        var item = new Item { Id = Guid.CreateVersion7(), ListId = list.Id, List = list, Name = name, Quantity = 1 };
        list.Items.Add(item);
        return item;
    }
}
