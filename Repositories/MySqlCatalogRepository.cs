using MocCafe.Models;
using MySqlConnector;

namespace MocCafe.Repositories;

public sealed class MySqlCatalogRepository : ICatalogRepository
{
    private readonly IReadOnlyList<Ingredient> _ingredients;
    private readonly IReadOnlyList<Product> _products;

    public MySqlCatalogRepository(string connectionString)
    {
        _ingredients = LoadIngredients(connectionString);
        _products = LoadProducts(connectionString);
        if (_products.Count == 0 || new[] { "Cốc", "Đường", "Trân châu" }
            .Except(_ingredients.Select(item => item.Name)).Any())
        {
            throw new InvalidOperationException("Thiếu dữ liệu mẫu trong MySQL.");
        }
    }

    public IReadOnlyList<Ingredient> GetIngredients() => _ingredients;
    public IReadOnlyList<Product> GetProducts() => _products;

    private static IReadOnlyList<Ingredient> LoadIngredients(string connectionString)
    {
        using var connection = new MySqlConnection(connectionString);
        connection.Open();
        using var command = new MySqlCommand("SELECT Ten, DonVi, Ton, Nguong FROM NguyenLieu ORDER BY Id", connection);
        using var reader = command.ExecuteReader();

        var ingredients = new List<Ingredient>();
        while (reader.Read())
        {
            ingredients.Add(new Ingredient(
                reader.GetString("Ten"),
                reader.GetString("DonVi"),
                reader.GetInt32("Ton"),
                reader.GetInt32("Nguong")));
        }

        return ingredients;
    }

    private static IReadOnlyList<Product> LoadProducts(string connectionString)
    {
        using var connection = new MySqlConnection(connectionString);
        connection.Open();
        using var command = new MySqlCommand("""
            SELECT m.Id, m.Ten, m.Gia, n.Ten AS NguyenLieu, c.DinhLuong
            FROM Mon m
            JOIN CongThuc c ON c.MonId = m.Id
            JOIN NguyenLieu n ON n.Id = c.NguyenLieuId
            WHERE m.DangBan = TRUE
            ORDER BY m.Id, n.Id
            """, connection);
        using var reader = command.ExecuteReader();

        var products = new List<Product>();
        int? previousId = null;
        var recipe = new Dictionary<string, int>();
        while (reader.Read())
        {
            int id = reader.GetInt32("Id");
            if (previousId != id)
            {
                previousId = id;
                recipe = new Dictionary<string, int>();
                products.Add(new Product(reader.GetString("Ten"), reader.GetDecimal("Gia"), recipe));
            }

            recipe.Add(reader.GetString("NguyenLieu"), reader.GetInt32("DinhLuong"));
        }

        return products;
    }
}
