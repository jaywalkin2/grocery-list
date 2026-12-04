using Microsoft.EntityFrameworkCore;

namespace GroceryList.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<ShoppingList> Lists => Set<ShoppingList>();
    public DbSet<Item> Items => Set<Item>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<User>(e =>
        {
            e.ToTable("users");
            e.Property(u => u.Email).HasMaxLength(320);
            e.HasIndex(u => u.Email).IsUnique();
            e.HasData(new User
            {
                Id = SeedData.DevUserId,
                Email = SeedData.DevUserEmail,
                PasswordHash = "!",
                CreatedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
            });
        });

        model.Entity<ShoppingList>(e =>
        {
            e.ToTable("lists");
            e.Property(l => l.Name).HasMaxLength(Validation.NameMaxLength);
            e.Property(l => l.ShareToken).HasMaxLength(64);
            e.HasIndex(l => l.ShareToken).IsUnique();
            e.HasIndex(l => l.OwnerId);
            e.HasOne(l => l.Owner).WithMany(u => u.Lists).HasForeignKey(l => l.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Item>(e =>
        {
            e.ToTable("items");
            e.Property(i => i.Name).HasMaxLength(Validation.NameMaxLength);
            e.Property(i => i.Category).HasMaxLength(Validation.CategoryMaxLength);
            e.ToTable(t => t.HasCheckConstraint("ck_items_quantity",
                $"quantity BETWEEN {Validation.QuantityMin} AND {Validation.QuantityMax}"));
            e.HasOne(i => i.List).WithMany(l => l.Items).HasForeignKey(i => i.ListId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
