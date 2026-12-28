using MocCafe.Models;

namespace MocCafe.ViewModels.Products;

public sealed class RecipeViewModel
{
    public RecipeViewModel(Product product, IReadOnlyDictionary<string, string> units)
    {
        Product = product;
        Ingredients = string.Join(", ", product.Recipe.Select(pair =>
            $"{pair.Key} {pair.Value} {units[pair.Key]}"));
    }

    public Product Product { get; }
    public string Ingredients { get; }
}
