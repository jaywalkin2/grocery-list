using System.Security.Cryptography;
using GroceryList.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GroceryList.Api.Endpoints;

public static class ListEndpoints
{
    public static void MapListEndpoints(this IEndpointRouteBuilder app)
    {
        var lists = app.MapGroup("/lists").WithTags("Lists");

        lists.MapGet("/", GetLists).WithName("getLists");
        lists.MapPost("/", CreateList).WithName("createList");
        lists.MapGet("/{id:guid}", GetList).WithName("getList");
        lists.MapPatch("/{id:guid}", RenameList).WithName("renameList");
        lists.MapDelete("/{id:guid}", DeleteList).WithName("deleteList");
    }

    private static async Task<Ok<List<ListSummary>>> GetLists(AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var result = await db.Lists.OwnedBy(user.UserId)
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new ListSummary(l.Id, l.Name, l.Items.Count, l.CreatedAt))
            .ToListAsync(ct);
        return TypedResults.Ok(result);
    }

    private static async Task<Results<Created<ListDetail>, ValidationProblem>> CreateList(
        CreateListRequest request, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var errors = new Validation.Errors();
        var name = Validation.Name(request.Name, errors);
        if (errors.Any) return TypedResults.ValidationProblem(errors.ToDictionary());

        var list = new ShoppingList
        {
            Id = Guid.CreateVersion7(),
            OwnerId = user.UserId,
            Name = name!,
            ShareToken = NewShareToken(),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Lists.Add(list);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/lists/{list.Id}", ToDetail(list));
    }

    private static async Task<Results<Ok<ListDetail>, NotFound>> GetList(
        Guid id, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var list = await db.Lists.OwnedBy(user.UserId)
            .Include(l => l.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(l => l.Id == id, ct);
        return list is null ? TypedResults.NotFound() : TypedResults.Ok(ToDetail(list));
    }

    private static async Task<Results<Ok<ListDetail>, NotFound, ValidationProblem>> RenameList(
        Guid id, RenameListRequest request, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var errors = new Validation.Errors();
        var name = Validation.Name(request.Name, errors);
        if (errors.Any) return TypedResults.ValidationProblem(errors.ToDictionary());

        var list = await db.Lists.OwnedBy(user.UserId)
            .Include(l => l.Items)
            .FirstOrDefaultAsync(l => l.Id == id, ct);
        if (list is null) return TypedResults.NotFound();

        list.Name = name!;
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(ToDetail(list));
    }

    private static async Task<Results<NoContent, NotFound>> DeleteList(
        Guid id, AppDbContext db, ICurrentUser user, CancellationToken ct)
    {
        var deleted = await db.Lists.OwnedBy(user.UserId).Where(l => l.Id == id).ExecuteDeleteAsync(ct);
        return deleted == 0 ? TypedResults.NotFound() : TypedResults.NoContent();
    }

    internal static ListDetail ToDetail(ShoppingList list) => new(
        list.Id,
        list.Name,
        list.ShareToken,
        list.CreatedAt,
        list.Items.OrderBy(i => i.Id).Select(ItemEndpoints.ToDto).ToList());

    // 16 random bytes, base64url: 22 characters, unguessable.
    private static string NewShareToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(16))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
