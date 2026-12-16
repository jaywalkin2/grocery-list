namespace GroceryList.Api.Endpoints;

public record ListSummary(Guid Id, string Name, int ItemCount, DateTimeOffset CreatedAt);

public record ListDetail(Guid Id, string Name, string ShareToken, DateTimeOffset CreatedAt, IReadOnlyList<ItemDto> Items);

public record ItemDto(Guid Id, string Name, int Quantity, string? Category, bool Checked);

public record CreateListRequest(string Name);

public record RenameListRequest(string Name);

public record CreateItemRequest(string Name, int Quantity, string? Category);

/// <summary>
/// Partial update: a null field is left as it is. Send an empty string to clear the category.
/// </summary>
public record UpdateItemRequest(string? Name, int? Quantity, string? Category, bool? Checked);

/// <summary>Public DTO for the shared page. No ids and nothing about the owner.</summary>
public record SharedList(string Name, IReadOnlyList<SharedItem> Items);

public record SharedItem(string Name, int Quantity, string? Category, bool Checked);
