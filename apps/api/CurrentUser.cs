using GroceryList.Api.Data;

namespace GroceryList.Api;

/// <summary>The user making the request. Every endpoint gets the owner from here.</summary>
public interface ICurrentUser
{
    Guid UserId { get; }
}

/// <summary>
/// Phase 1: there is no auth, so everyone is the seeded development user.
/// Phase 3 replaces this class with one that reads the user id from the JWT.
/// </summary>
public sealed class SeededCurrentUser : ICurrentUser
{
    public Guid UserId => SeedData.DevUserId;
}
