namespace GroceryList.Api;

/// <summary>Input rules shared by every endpoint. The web app's actions apply the same rules.</summary>
public static class Validation
{
    public const int NameMaxLength = 100;
    public const int CategoryMaxLength = 50;
    public const int QuantityMin = 1;
    public const int QuantityMax = 999;

    public sealed class Errors
    {
        private readonly Dictionary<string, string[]> _errors = new(StringComparer.Ordinal);
        public bool Any => _errors.Count > 0;
        public IDictionary<string, string[]> ToDictionary() => _errors;
        public void Add(string field, string message) => _errors[field] = [message];
    }

    /// <summary>Trims the name. Returns null and records an error if it's empty or too long.</summary>
    public static string? Name(string? value, Errors errors, string field = "name")
    {
        var trimmed = value?.Trim() ?? "";
        if (trimmed.Length == 0)
        {
            errors.Add(field, "Name is required.");
            return null;
        }
        if (trimmed.Length > NameMaxLength)
        {
            errors.Add(field, $"Name must be {NameMaxLength} characters or fewer.");
            return null;
        }
        return trimmed;
    }

    public static int? Quantity(int value, Errors errors, string field = "quantity")
    {
        if (value is < QuantityMin or > QuantityMax)
        {
            errors.Add(field, $"Quantity must be a whole number from {QuantityMin} to {QuantityMax}.");
            return null;
        }
        return value;
    }

    /// <summary>Trims the category. Empty becomes null. Records an error if it's too long.</summary>
    public static string? Category(string? value, Errors errors, string field = "category")
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed)) return null;
        if (trimmed.Length > CategoryMaxLength)
        {
            errors.Add(field, $"Category must be {CategoryMaxLength} characters or fewer.");
            return null;
        }
        return trimmed;
    }
}
