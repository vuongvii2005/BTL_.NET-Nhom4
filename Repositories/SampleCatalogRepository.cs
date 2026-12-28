using MocCafe.Models;

namespace MocCafe.Repositories;

public sealed class SampleCatalogRepository : ICatalogRepository
{
    public IReadOnlyList<Ingredient> GetIngredients()
    {
        return
        [
            new Ingredient("Cà phê", "g", 500, 100),
            new Ingredient("Trà", "ml", 3_000, 500),
            new Ingredient("Sữa", "ml", 2_000, 300),
            new Ingredient("Đường", "g", 1_000, 200),
            new Ingredient("Trân châu", "g", 300, 90),
            new Ingredient("Matcha", "g", 200, 50),
            new Ingredient("Cốc", "cái", 100, 20)
        ];
    }

    public IReadOnlyList<Product> GetProducts()
    {
        return
        [
            new Product("Cà phê sữa đá", 25_000, new Dictionary<string, int>
            {
                ["Cà phê"] = 20,
                ["Sữa"] = 30
            }),
            new Product("Trà sữa", 30_000, new Dictionary<string, int>
            {
                ["Trà"] = 150,
                ["Sữa"] = 50
            }),
            new Product("Cà phê đen", 20_000, new Dictionary<string, int>
            {
                ["Cà phê"] = 25
            }),
            new Product("Matcha latte", 39_000, new Dictionary<string, int>
            {
                ["Matcha"] = 8,
                ["Sữa"] = 120
            }),
            new Product("Bạc xỉu", 29_000, new Dictionary<string, int>
            {
                ["Cà phê"] = 15,
                ["Sữa"] = 60
            }),
            new Product("Trà tươi", 18_000, new Dictionary<string, int>
            {
                ["Trà"] = 200
            })
        ];
    }
}
