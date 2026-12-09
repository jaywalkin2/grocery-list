namespace GroceryList.Api.Data;

public class User
{
    public Guid Id { get; set; }
    public required string Email { get; set; }

    // Phase 3 stores an ASP.NET Core Identity hash here. "!" can never match a hash.
    public required string PasswordHash { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public List<ShoppingList> Lists { get; set; } = [];
}

public class ShoppingList
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public User Owner { get; set; } = null!;
    public required string Name { get; set; }
    public required string ShareToken { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public List<Item> Items { get; set; } = [];
}

public class Item
{
    public Guid Id { get; set; }
    public Guid ListId { get; set; }
    public ShoppingList List { get; set; } = null!;
    public required string Name { get; set; }
    public int Quantity { get; set; }
    public string? Category { get; set; }
    public bool Checked { get; set; }
}
