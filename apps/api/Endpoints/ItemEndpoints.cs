using GroceryList.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GroceryList.Api.Endpoints;

public static class ItemEndpoints
{
    public static void MapItemEndpoints(this IEndpointRouteBuilder app)
    {
        var items = app.MapGroup("/lists/{listId:guid}/items").WithTags("Items");

        items.MapPost("/", CreateItem).WithName("createItem");
        items.MapPatch("/{itemId:guid}", UpdateItem).WithName("updateItem");
        items.MapDelete("/{itemId:guid}", DeleteItem).WithName("deleteItem");
    }

    private static async Task<Results<Created<ItemDto>, NotFound, ValidationProblem>> CreateItem(
        Guid listId, CreateItemRequest request, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var errors = new Validation.Errors();
        var name = Validation.Name(request.Name, errors);
        var quantity = Validation.Quantity(request.Quantity, errors);
        var category = Validation.Category(request.Category, errors);
        if (errors.Any) return TypedResults.ValidationProblem(errors.ToDictionary());

        if (!await db.ListIsOwnedAsync(user.UserId, listId, ct)) return TypedResults.NotFound();

        var item = new Item
        {
            Id = Guid.CreateVersion7(),
            ListId = listId,
            Name = name!,
            Quantity = quantity!.Value,
            Category = category,
        };
        db.Items.Add(item);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/lists/{listId}/items/{item.Id}", ToDto(item));
    }

    private static async Task<Results<Ok<ItemDto>, NotFound, ValidationProblem>> UpdateItem(
        Guid listId, Guid itemId, UpdateItemRequest request, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var errors = new Validation.Errors();
        var name = request.Name is null ? null : Validation.Name(request.Name, errors);
        var quantity = request.Quantity is null ? null : Validation.Quantity(request.Quantity.Value, errors);
        var category = request.Category is null ? null : Validation.Category(request.Category, errors);
        if (errors.Any) return TypedResults.ValidationProblem(errors.ToDictionary());

        var item = await db.Items.InOwnedList(user.UserId, listId).FirstOrDefaultAsync(i => i.Id == itemId, ct);
        if (item is null) return TypedResults.NotFound();

        if (name is not null) item.Name = name;
        if (quantity is not null) item.Quantity = quantity.Value;
        if (request.Category is not null) item.Category = category;
        if (request.Checked is not null) item.Checked = request.Checked.Value;
        await db.SaveChangesAsync(ct);

        return TypedResults.Ok(ToDto(item));
    }

    private static async Task<Results<NoContent, NotFound>> DeleteItem(
        Guid listId, Guid itemId, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var deleted = await db.Items.InOwnedList(user.UserId, listId).Where(i => i.Id == itemId).ExecuteDeleteAsync(ct);
        return deleted == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }

    internal static ItemDto ToDto(Item item) => new(item.Id, item.Name, item.Quantity, item.Category, item.Checked);
}
