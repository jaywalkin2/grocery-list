using GroceryList.Api.Data;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace GroceryList.Api.Endpoints;

public static class SharedEndpoints
{
    public static void MapSharedEndpoints(this IEndpointRouteBuilder app)
    {
        // Public: no owner check, the token is the only key.
        app.MapGet("/shared/{token}", GetShared).WithTags("Shared").WithName("getSharedList");
    }

    private static async Task<Results<Ok<SharedList>, NotFound>> GetShared(string token, AppDbContext db, CancellationToken ct)
    {
        var list = await db.Lists
            .Where(l => l.ShareToken == token)
            .Select(l => new SharedList(
                l.Name,
                l.Items.OrderBy(i => i.Id)
                    .Select(i => new SharedItem(i.Name, i.Quantity, i.Category, i.Checked))
                    .ToList()))
            .FirstOrDefaultAsync(ct);
        return list is null ? TypedResults.NotFound() : TypedResults.Ok(list);
    }
}
