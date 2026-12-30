using MocCafe.Models;

namespace MocCafe.Services;

public sealed class InventoryService(Catalog catalog)
{
    private readonly Dictionary<int, Ingredient> _stock = catalog.Ingredients.ToDictionary(i => i.Id);

    private Dictionary<int, int> PerCup(OrderLine line)
    {
        var product = catalog.Products.SingleOrDefault(p => p.Id == line.Product.Id);
        if (product == null || !product.Active || product.Recipe.Count == 0 ||
            product.Name != line.Product.Name || product.Price != line.Product.Price ||
            product.LargePrice != line.Product.LargePrice || !product.Recipe.SequenceEqual(line.Product.Recipe))
            throw new InvalidOperationException("Món hoặc giá đã thay đổi. Chọn lại món.");
        if (line.Sugar is < 0 or > 100 || line.Note.Length > 150 || line.Ice.Length is 0 or > 30)
            throw new InvalidOperationException("Kiểm tra mức đường, đá và ghi chú.");

        var result = new Dictionary<int, int>();
        foreach (var part in product.Recipe)
        {
            int amount = line.Large ? part.Large : part.Medium;
            if (_stock[part.IngredientId].IsSugar)
                amount = (int)Math.Ceiling(amount * (decimal)line.Sugar / 100);
            if (amount > 0) result.Add(part.IngredientId, amount);
        }
        if (line.Topping is { } extra)
        {
            if (!extra.Active || !catalog.Toppings.Contains(extra))
                throw new InvalidOperationException("Topping đã thay đổi. Chọn lại topping.");
            result[extra.IngredientId] = checked(result.GetValueOrDefault(extra.IngredientId) + extra.Amount);
        }
        if (result.Count == 0) throw new InvalidOperationException("Món thiếu công thức.");
        return result;
    }

    public Dictionary<int, int> CalculateRequirements(IEnumerable<OrderLine> lines)
    {
        var required = new Dictionary<int, int>();
        foreach (var line in lines)
        {
            if (line.Quantity is < 1 or > 99) throw new InvalidOperationException("Nhập từ 1 đến 99 ly mỗi dòng.");
            foreach (var (id, amount) in PerCup(line))
            {
                // Nhiều món có thể dùng chung một nguyên liệu nên phải cộng dồn cả đơn.
                long total = required.GetValueOrDefault(id) + (long)amount * line.Quantity;
                if (total > _stock[id].Stock) throw new InvalidOperationException($"Không đủ {_stock[id].Name}.");
                required[id] = (int)total;
            }
        }
        return required;
    }

    // Nguyên liệu nào đủ pha ít ly nhất thì lấy số đó làm số ly còn bán được.
    public int Available(OrderLine line, IReadOnlyDictionary<int, int> reserved)
        => PerCup(line).Min(p => Math.Max(0, _stock[p.Key].Stock - reserved.GetValueOrDefault(p.Key)) / p.Value);

    public decimal? Cost(OrderLine line)
    {
        decimal? total = 0;
        foreach (var (id, amount) in PerCup(line)) total += _stock[id].Cost * amount;
        return total;
    }
}
