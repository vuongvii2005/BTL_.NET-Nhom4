using MocCafe.Models;

namespace MocCafe.ViewModels.Inventory;

public sealed record IngredientViewModel(Ingredient Ingredient, int Remaining)
{
    public int Used => Ingredient.InitialStock - Remaining;
    public bool IsLow => Remaining <= Ingredient.WarningLevel;
    public string Status => IsLow ? "Sắp hết" : "Đủ hàng";
}
