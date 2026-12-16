namespace GroceryList.Api.Tests.Unit;

/// <summary>
/// The input rules from PLAN.md. The web app's validation.ts applies the same rules,
/// so a change here should come with the same change there.
/// </summary>
public class ValidationTests
{
    [Theory]
    [InlineData("Milk", "Milk")]
    [InlineData("  Milk  ", "Milk")]
    [InlineData("a", "a")]
    public void Name_is_trimmed_and_accepted(string input, string expected)
    {
        var errors = new Validation.Errors();

        Assert.Equal(expected, Validation.Name(input, errors));
        Assert.False(errors.Any);
    }

    [Fact]
    public void Name_of_exactly_100_characters_is_accepted()
    {
        var errors = new Validation.Errors();

        Assert.Equal(new string('a', 100), Validation.Name(new string('a', 100), errors));
        Assert.False(errors.Any);
    }

    [Fact]
    public void Name_is_measured_after_trimming()
    {
        var errors = new Validation.Errors();

        Assert.NotNull(Validation.Name($"  {new string('a', 100)}  ", errors));
        Assert.False(errors.Any);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Missing_name_is_an_error(string? input)
    {
        var errors = new Validation.Errors();

        Assert.Null(Validation.Name(input, errors));
        Assert.Equal(["name"], errors.ToDictionary().Keys);
    }

    [Fact]
    public void Name_over_100_characters_is_an_error()
    {
        var errors = new Validation.Errors();

        Assert.Null(Validation.Name(new string('a', 101), errors));
        Assert.Equal(["name"], errors.ToDictionary().Keys);
    }

    [Fact]
    public void Error_uses_the_given_field_name()
    {
        var errors = new Validation.Errors();

        Validation.Name("", errors, field: "listName");

        Assert.Equal(["listName"], errors.ToDictionary().Keys);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(999)]
    public void Quantity_from_1_to_999_is_accepted(int input)
    {
        var errors = new Validation.Errors();

        Assert.Equal(input, Validation.Quantity(input, errors));
        Assert.False(errors.Any);
    }

    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1000)]
    [InlineData(int.MaxValue)]
    public void Quantity_outside_1_to_999_is_an_error(int input)
    {
        var errors = new Validation.Errors();

        Assert.Null(Validation.Quantity(input, errors));
        Assert.Equal(["quantity"], errors.ToDictionary().Keys);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_category_becomes_null(string? input)
    {
        var errors = new Validation.Errors();

        Assert.Null(Validation.Category(input, errors));
        Assert.False(errors.Any);
    }

    [Theory]
    [InlineData("Dairy", "Dairy")]
    [InlineData("  Dairy ", "Dairy")]
    public void Category_is_trimmed(string input, string expected)
    {
        var errors = new Validation.Errors();

        Assert.Equal(expected, Validation.Category(input, errors));
        Assert.False(errors.Any);
    }

    [Fact]
    public void Category_of_exactly_50_characters_is_accepted()
    {
        var errors = new Validation.Errors();

        Assert.Equal(new string('a', 50), Validation.Category(new string('a', 50), errors));
        Assert.False(errors.Any);
    }

    [Fact]
    public void Category_over_50_characters_is_an_error()
    {
        var errors = new Validation.Errors();

        Assert.Null(Validation.Category(new string('a', 51), errors));
        Assert.Equal(["category"], errors.ToDictionary().Keys);
    }

    [Fact]
    public void Errors_on_several_fields_are_all_kept()
    {
        var errors = new Validation.Errors();

        Validation.Name("", errors);
        Validation.Quantity(0, errors);
        Validation.Category(new string('a', 51), errors);

        Assert.Equal(["category", "name", "quantity"], errors.ToDictionary().Keys.Order(StringComparer.Ordinal));
    }
}
