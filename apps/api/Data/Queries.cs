using Microsoft.EntityFrameworkCore;

namespace GroceryList.Api.Data;

/// <summary>
/// Owner scoping. Every list or item lookup goes through one of these, so a list
/// or item that belongs to someone else looks exactly like one that doesn't exist.
/// </summary>
public static class Queries
{
    public static IQueryable<ShoppingList> OwnedBy(this IQueryable<ShoppingList> lists, Guid ownerId) =>
        lists.Where(l => l.OwnerId == ownerId);

    public static IQueryable<Item> InOwnedList(this IQueryable<Item> items, Guid ownerId, Guid listId) =>
        items.Where(i => i.ListId == listId && i.List.OwnerId == ownerId);

    public static Task<bool> ListIsOwnedAsync(this AppDbContext db, Guid ownerId, Guid listId, CancellationToken ct) =>
        db.Lists.OwnedBy(ownerId).AnyAsync(l => l.Id == listId, ct);
}
