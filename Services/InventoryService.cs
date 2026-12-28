using MocCafe.Models;

namespace MocCafe.Services;

public sealed class InventoryService
{
    private readonly Dictionary<string, int> _stock;

    public InventoryService(IReadOnlyList<Ingredient> ingredients)
    {
        Ingredients = ingredients;
        _stock = ingredients.ToDictionary(item => item.Name, item => item.InitialStock);
    }

    public IReadOnlyList<Ingredient> Ingredients { get; }

    public int GetStock(string name) => _stock[name];

    public IReadOnlyDictionary<string, int> CalculateRequirements(Order order)
    {
        var required = Ingredients.ToDictionary(item => item.Name, _ => 0);

        foreach (var line in order.Lines)
        {
            // Làm tròn định lượng từng ly trước khi nhân số lượng.
            decimal sizeFactor = line.Large ? 1.25m : 1m;
            foreach (var (ingredient, amount) in line.Product.Recipe)
            {
                int perCup = (int)Math.Ceiling(amount * sizeFactor);
                required[ingredient] += perCup * line.Quantity;
            }

            int sugarPerCup = line.Large ? 30 : 20;
            required["Đường"] += line.Quantity * sugarPerCup * line.Sugar / 100;
            required["Cốc"] += line.Quantity;

            if (line.Pearls)
            {
                required["Trân châu"] += 30 * line.Quantity;
            }
        }

        return required;
    }

    internal IReadOnlyList<StockDeduction> PrepareDeductions(Order order)
    {
        var deductions = new List<StockDeduction>();
        foreach (var (ingredient, amount) in CalculateRequirements(order))
        {
            if (amount > _stock[ingredient])
            {
                throw new InvalidOperationException($"Không đủ {ingredient}. Vui lòng sửa đơn.");
            }

            if (amount > 0)
            {
                deductions.Add(new StockDeduction(ingredient, _stock[ingredient], amount));
            }
        }

        return deductions;
    }

    internal void ApplyDeductions(IReadOnlyList<StockDeduction> deductions)
    {
        foreach (var item in deductions)
        {
            _stock[item.Ingredient] -= item.Amount;
        }
    }
}
