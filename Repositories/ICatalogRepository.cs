using MocCafe.Models;

namespace MocCafe.Repositories;

public interface ICatalogRepository
{
    Catalog GetCatalog();
    void SaveProduct(Product product);
    void SaveIngredient(Ingredient ingredient);
    void SaveTopping(Topping topping);
    List<Supplier> Suppliers();
    void SaveSupplier(Supplier supplier);
    void AdjustStock(int ingredientId, MovementType type, int quantity, decimal price, int? supplierId, string note, int before);
    List<StockMovement> Movements(int ingredientId);
}
