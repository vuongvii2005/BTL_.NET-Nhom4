using MocCafe.Models;

namespace MocCafe.Repositories;

public interface ICatalogRepository
{
    IReadOnlyList<Product> GetProducts();
    IReadOnlyList<Ingredient> GetIngredients();
}
