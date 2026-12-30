namespace MocCafe.Models;

public sealed record Portion(int IngredientId, int Medium, int Large);

public sealed record Product(int Id, string Name, string Group, decimal Price, decimal LargePrice,
    bool Active, IReadOnlyList<Portion> Recipe, byte[]? Image = null)
{
    public string Status => Active ? "Đang bán" : "Tạm ngừng";
}

public sealed record Topping(int Id, string Name, decimal Price, int IngredientId, int Amount, bool Active)
{
    public string Status => Active ? "Đang bán" : "Tạm ngừng";
    public override string ToString() => $"{Name} (+{Price:N0} đ)";
}

public sealed record Catalog(IReadOnlyList<Ingredient> Ingredients, IReadOnlyList<Product> Products,
    IReadOnlyList<Topping> Toppings);
